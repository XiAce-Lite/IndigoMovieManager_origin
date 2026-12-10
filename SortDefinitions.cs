namespace IndigoMovieManager
{
    /// <summary>
    /// ソート ID の単一定義。SQL ORDER BY とメモリ上ソートの両方に使用する。
    /// </summary>
    internal static class SortDefinitions
    {
        /// <summary>ランダムソート（ID 28）用シード。コンボで「ランダム」を選んだときだけ更新する。</summary>
        public static int RandomSeed { get; private set; } = Environment.TickCount;

        public static void ReseedRandom() => RandomSeed = Random.Shared.Next();

        public static string GetSqlOrderClause(string id)
        {
            return id switch
            {
                "0" => "last_date desc",
                "1" => "last_date",
                "2" => "file_date desc",
                "3" => "file_date",
                "6" => "Score desc",
                "7" => "Score",
                "8" => "view_count desc",
                "9" => "view_count",
                "10" => "kana",
                "11" => "kana desc",
                "12" => "movie_name",
                "13" => "movie_name desc",
                "14" => "movie_path",
                "15" => "movie_path desc",
                "16" => "movie_size desc",
                "17" => "movie_size",
                "18" => "regist_date desc",
                "19" => "regist_date",
                "20" => "movie_length desc",
                "21" => "movie_length",
                "22" => "comment1",
                "23" => "comment1 desc",
                "24" => "comment2",
                "25" => "comment2 desc",
                "26" => "comment3",
                "27" => "comment3 desc",
                "28" => "movie_id",
                _ => "",
            };
        }

        /// <summary>
        /// メモリ上で並べ替える。
        /// <paramref name="groupKey"/> があるときは、そのキーで固めてからコンボのソートを第2キーにする。
        /// </summary>
        public static IEnumerable<MovieRecords> Apply(
            string id,
            IEnumerable<MovieRecords> source,
            Func<MovieRecords, string> groupKey = null)
        {
            IOrderedEnumerable<MovieRecords> grouped = groupKey == null
                ? null
                : source.OrderBy(x => groupKey(x) ?? "", StringComparer.OrdinalIgnoreCase);

            return id switch
            {
                "0" => Order(grouped, source, x => x.Last_Date, descending: true),
                "1" => Order(grouped, source, x => x.Last_Date, descending: false),
                "2" => Order(grouped, source, x => x.File_Date, descending: true),
                "3" => Order(grouped, source, x => x.File_Date, descending: false),
                "6" => Order(grouped, source, x => x.Score, descending: true),
                "7" => Order(grouped, source, x => x.Score, descending: false),
                "8" => Order(grouped, source, x => x.View_Count, descending: true),
                "9" => Order(grouped, source, x => x.View_Count, descending: false),
                "10" => Order(grouped, source, x => x.Kana, descending: false),
                "11" => Order(grouped, source, x => x.Kana, descending: true),
                "12" => Order(grouped, source, x => x.Movie_Name, descending: false),
                "13" => Order(grouped, source, x => x.Movie_Name, descending: true),
                "14" => Order(grouped, source, x => x.Movie_Path, descending: false),
                "15" => Order(grouped, source, x => x.Movie_Path, descending: true),
                "16" => Order(grouped, source, x => x.Movie_Size, descending: true),
                "17" => Order(grouped, source, x => x.Movie_Size, descending: false),
                "18" => Order(grouped, source, x => x.Regist_Date, descending: true),
                "19" => Order(grouped, source, x => x.Regist_Date, descending: false),
                "20" => Order(grouped, source, x => x.Movie_Length, descending: true),
                "21" => Order(grouped, source, x => x.Movie_Length, descending: false),
                "22" => Order(grouped, source, x => x.Comment1, descending: false),
                "23" => Order(grouped, source, x => x.Comment1, descending: true),
                "24" => Order(grouped, source, x => x.Comment2, descending: false),
                "25" => Order(grouped, source, x => x.Comment2, descending: true),
                "26" => Order(grouped, source, x => x.Comment3, descending: false),
                "27" => Order(grouped, source, x => x.Comment3, descending: true),
                "28" => Order(grouped, source, x => HashCode.Combine(RandomSeed, x.Movie_Id), descending: false),
                _ => grouped ?? source,
            };
        }

        private static IEnumerable<MovieRecords> Order<TKey>(
            IOrderedEnumerable<MovieRecords> grouped,
            IEnumerable<MovieRecords> source,
            Func<MovieRecords, TKey> keySelector,
            bool descending)
        {
            if (grouped != null)
            {
                return descending
                    ? grouped.ThenByDescending(keySelector)
                    : grouped.ThenBy(keySelector);
            }

            return descending
                ? source.OrderByDescending(keySelector)
                : source.OrderBy(keySelector);
        }
    }
}
