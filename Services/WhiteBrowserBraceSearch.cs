using System.Data.SQLite;
using System.IO;
using System.Text.RegularExpressions;
using IndigoMovieManager.Thumbnail;

namespace IndigoMovieManager.Services
{
    /// <summary>
    /// WhiteBrowser 互換の { } 検索を解釈する。
    /// 先頭が "::" のときは組み込み特殊コマンド、それ以外は SQL の WHERE 句として扱う。
    /// </summary>
    internal static class WhiteBrowserBraceSearch
    {
        // SQL インジェクション/破壊的操作を防ぐためのキーワード（単語単位で判定）。
        private static readonly string[] BannedSqlTokens =
        [
            "INSERT", "UPDATE", "DELETE", "DROP", "ATTACH", "DETACH", "PRAGMA", "ALTER", "CREATE",
            "REPLACE", "VACUUM", "REINDEX",
        ];

        public static bool TryApply(
            IReadOnlyList<MovieRecords> source,
            string inner,
            MovieListFilterContext context,
            out IReadOnlyList<MovieRecords> filtered,
            out Func<MovieRecords, string> groupKey)
        {
            filtered = source;
            groupKey = null;

            if (string.IsNullOrWhiteSpace(inner))
            {
                filtered = [];
                return true;
            }

            string normalized = inner.Trim();
            if (normalized.StartsWith("::", StringComparison.Ordinal))
            {
                return TryApplySpecialCommand(
                    source,
                    normalized[2..].Trim(),
                    context,
                    out filtered,
                    out groupKey);
            }

            if (!IsSafeWhereClause(normalized))
            {
                filtered = [];
                return true;
            }

            if (string.IsNullOrEmpty(context?.DbFullPath))
            {
                filtered = [];
                return true;
            }

            HashSet<long> ids = QueryMovieIds(context.DbFullPath, normalized);
            filtered = [.. source.Where(x => ids.Contains(x.Movie_Id))];
            return true;
        }

        private static bool TryApplySpecialCommand(
            IReadOnlyList<MovieRecords> source,
            string command,
            MovieListFilterContext context,
            out IReadOnlyList<MovieRecords> filtered,
            out Func<MovieRecords, string> groupKey)
        {
            filtered = source;
            groupKey = null;

            switch (command.ToLowerInvariant())
            {
                case "duplication":
                case "duplications":
                    HashSet<string> dupHashes = [.. source
                        .GroupBy(x => x.Hash)
                        .Where(g => !string.IsNullOrEmpty(g.Key) && g.Count() > 1)
                        .Select(g => g.Key)];

                    filtered = [.. source.Where(x => dupHashes.Contains(x.Hash))];
                    groupKey = static x => x.Hash ?? "";
                    return true;

                case "namedup":
                case "namedups":
                case "nameduplication":
                case "nameduplications":
                    filtered = FilterNameDuplicates(source, exact: false);
                    groupKey = static x => NormalizeDuplicateNameKey(
                        ThumbnailMovieNaming.GetMovieBody(x),
                        exact: false);
                    return true;

                case "namedupexact":
                case "namedupexacts":
                    filtered = FilterNameDuplicates(source, exact: true);
                    groupKey = static x => NormalizeDuplicateNameKey(
                        ThumbnailMovieNaming.GetMovieBody(x),
                        exact: true);
                    return true;

                case "nofile":
                    filtered = [.. source.Where(x => !File.Exists(x.Movie_Path ?? ""))];
                    return true;

                case "error":
                    ThumbnailLayoutCache cache = context?.ThumbnailCache;
                    if (cache == null)
                    {
                        filtered = [];
                    }
                    else
                    {
                        SkinEngine engine = context.CurrentSkinEngine;
                        ThumbnailHashSyncContext hashSyncContext =
                            ThumbnailHashSync.ForDatabase(context?.DbFullPath);
                        filtered = [.. source.Where(x =>
                            ThumbnailTabErrorDetector.IsErrorForEngine(x, engine, cache, hashSyncContext))];
                    }

                    return true;

                default:
                    filtered = [];
                    return true;
            }
        }

        private static bool IsSafeWhereClause(string clause)
        {
            if (string.IsNullOrWhiteSpace(clause))
            {
                return false;
            }

            if (clause.Contains(';', StringComparison.Ordinal)
                || clause.Contains("--", StringComparison.Ordinal)
                || clause.Contains("/*", StringComparison.Ordinal))
            {
                return false;
            }

            // 単語単位で禁止語を判定する（create_time のような列名を誤検知しないため）。
            foreach (string token in BannedSqlTokens)
            {
                if (Regex.IsMatch(clause, $@"\b{token}\b", RegexOptions.IgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        private static IReadOnlyList<MovieRecords> FilterNameDuplicates(
            IReadOnlyList<MovieRecords> source,
            bool exact)
        {
            List<MovieRecords> result = [];
            foreach (IGrouping<string, MovieRecords> group in source.GroupBy(x =>
                NormalizeDuplicateNameKey(ThumbnailMovieNaming.GetMovieBody(x), exact)))
            {
                if (string.IsNullOrEmpty(group.Key))
                {
                    continue;
                }

                MovieRecords[] items = [.. group];
                if (items.Length < 2)
                {
                    continue;
                }

                // 同一ハッシュだけのグループは実体コピーなので {::duplication} に任せる。
                // ハッシュが複数あるグループからコピー行だけ除くと 1 件残りになるので、グループごと残す。
                HashSet<string> hashes = [.. items.Select(x => x.Hash ?? "")];
                if (hashes.Count == 1 && !string.IsNullOrEmpty(items[0].Hash))
                {
                    continue;
                }

                result.AddRange(items);
            }

            return result;
        }

        /// <summary>
        /// ファイル名ボディの重複判定キー。
        /// exact=false: 末尾1文字・区切り付き cd/part/u/uc/unc* 等を吸収する緩いモード。
        /// exact=true: ゼロ埋めと区切りのみ統一し、シリーズ文字（A/B）や cd1/part1 は残す。
        /// </summary>
        internal static string NormalizeDuplicateNameKey(string body, bool exact = false)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return "";
            }

            string normalized = body.Trim().ToLowerInvariant();
            normalized = Regex.Replace(normalized, @"[\s._]+", "-");
            normalized = Regex.Replace(normalized, @"-+", "-").Trim('-');

            if (!exact)
            {
                // 区切り必須（xxdvd100 のような略号内 dvd を誤って剥がさない）。長い接尾辞を先に。
                // -unc* は -unc / -uncensored など -unc 以降をまとめて吸収（小文字化済み）。
                normalized = Regex.Replace(normalized, @"-(?:cd|dvd|disc|part|pt)\d+$", "");
                normalized = Regex.Replace(normalized, @"-(?:unc[a-z0-9-]*|4k|sample|uc|u)$", "");
                normalized = normalized.Trim('-');

                // 区切りなし品番（xxdvd100）は英字と数字の境界で分割する
                normalized = Regex.Replace(
                    normalized,
                    @"([a-z]+)(\d{2,7})([a-z]?)$",
                    "$1-$2$3");
            }

            Match m = Regex.Match(
                normalized,
                exact
                    ? @"^(?<prefix>[a-z0-9]+(?:-[a-z0-9]+)*?)-?(?<digits>0*\d{2,7})(?<suffix>[a-z0-9-]*)$"
                    : @"^(?<prefix>[a-z0-9]+(?:-[a-z0-9]+)*?)-?(?<digits>0*\d{2,7})(?<suffix>[a-z]?)$",
                RegexOptions.IgnoreCase);
            if (!m.Success)
            {
                return normalized;
            }

            string prefix = m.Groups["prefix"].Value.Trim('-');
            string digits = m.Groups["digits"].Value.TrimStart('0');
            if (string.IsNullOrEmpty(prefix) || string.IsNullOrEmpty(digits))
            {
                return normalized;
            }

            string suffix = m.Groups["suffix"].Value;
            if (exact && !string.IsNullOrEmpty(suffix))
            {
                return $"{prefix}-{digits}{suffix}";
            }

            return $"{prefix}-{digits}";
        }

        private static HashSet<long> QueryMovieIds(string dbFullPath, string whereClause)
        {
            HashSet<long> ids = [];
            try
            {
                using SQLiteConnection connection = new($"Data Source={dbFullPath}");
                connection.Open();
                using SQLiteCommand cmd = connection.CreateCommand();
                cmd.CommandText = $"SELECT movie_id FROM movie WHERE ({whereClause})";
                using SQLiteDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    if (reader[0] != DBNull.Value)
                    {
                        ids.Add(Convert.ToInt64(reader[0]));
                    }
                }
            }
            catch
            {
                return [];
            }

            return ids;
        }
    }
}
