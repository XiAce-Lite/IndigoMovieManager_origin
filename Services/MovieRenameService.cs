using System.IO;

namespace IndigoMovieManager.Services
{
    internal static class MovieRenameService
    {
        /// <summary>
        /// 親フォルダは変えず、ファイル名（ボディ＋拡張子）だけ差し替えた新パスを返す。
        /// フルパス文字列の Replace だと、親フォルダ名とボディが同じときに誤ってフォルダ側を置換する。
        /// </summary>
        public static string BuildRenamedMoviePath(string currentPath, string newBody, string newExtension)
        {
            string directory = Path.GetDirectoryName(currentPath);
            string fileName = (newBody ?? "") + (newExtension ?? "");
            if (string.IsNullOrEmpty(directory))
            {
                return fileName;
            }

            return Path.Combine(directory, fileName);
        }

        public static void RenameThumbnailFiles(
            string thumbFolder,
            string dbName,
            string checkFileName,
            string newMovieName,
            string hash,
            MovieRecords item)
        {
            string resolvedFolder = string.IsNullOrEmpty(thumbFolder)
                ? Path.Combine(Directory.GetCurrentDirectory(), "Thumb", dbName)
                : thumbFolder;

            if (!Path.Exists(resolvedFolder))
            {
                return;
            }

            DirectoryInfo di = new(resolvedFolder);
            EnumerationOptions enumOption = new() { RecurseSubdirectories = true };
            IEnumerable<FileInfo> ssFiles = di.EnumerateFiles($"*{checkFileName}.#{hash}*.jpg", enumOption);
            foreach (FileInfo thumbFile in ssFiles)
            {
                string oldFilePath = thumbFile.FullName;
                string newFilePath = oldFilePath.Replace(checkFileName, newMovieName, StringComparison.CurrentCultureIgnoreCase);
                if (item.ThumbPathWpfSkin == oldFilePath) { item.ThumbPathWpfSkin = newFilePath; }
                if (item.ThumbPathWb == oldFilePath) { item.ThumbPathWb = newFilePath; }
                if (item.ThumbDetail == oldFilePath) { item.ThumbDetail = newFilePath; }
                thumbFile.MoveTo(newFilePath, true);
            }
        }

        public static void RenameBookmarkFiles(
            string bookmarkFolder,
            string dbName,
            string checkFileName,
            string newMovieName)
        {
            string resolvedFolder = string.IsNullOrEmpty(bookmarkFolder)
                ? Path.Combine(Directory.GetCurrentDirectory(), "bookmark", dbName)
                : bookmarkFolder;

            if (!Path.Exists(resolvedFolder))
            {
                return;
            }

            DirectoryInfo di = new(resolvedFolder);
            EnumerationOptions enumOption = new() { RecurseSubdirectories = true };
            IEnumerable<FileInfo> ssFiles = di.EnumerateFiles($"*{checkFileName}*.jpg", enumOption);
            foreach (FileInfo bookMarkJpg in ssFiles)
            {
                string dstFile = bookMarkJpg.FullName.Replace(checkFileName, newMovieName, StringComparison.CurrentCultureIgnoreCase);
                File.Move(bookMarkJpg.FullName, dstFile, true);
            }
        }
    }
}
