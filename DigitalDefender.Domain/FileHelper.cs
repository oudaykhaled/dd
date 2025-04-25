using System.Runtime.InteropServices;

namespace DigitalDefender.Domain
{
    /// <summary>
    /// Class File.
    /// </summary>
    public class FileHelper
    {
        private string[] types = new string[] { "word", "powerpoint", "excel", "visio", "pdf", "plain", "html", "image/tiff", "image", "xml", "video", "audio", "rtf" };

        /// <summary>
        /// Gets the get application path.
        /// </summary>
        /// <value>The get application path.</value>
        public string GetApplicationPath
        {
            get
            {
                string codeBase = System.Reflection.Assembly.GetExecutingAssembly().GetName().CodeBase;
                UriBuilder uri = new UriBuilder(codeBase);
                string path = Uri.UnescapeDataString(uri.Path);
                return System.IO.Path.GetDirectoryName(path);
            }
        }

        /// <summary>
        /// Gets the disk free space ex.
        /// </summary>
        /// <param name="lpDirectoryNameout">The lp directory nameout.</param>
        /// <param name="lpFreeBytesAvailable">The lp free bytes available.</param>
        /// <param name="lpTotalNumberOfBytes">The lp total number of bytes.</param>
        /// <param name="lpTotalNumberOfFreeBytes">The lp total number of free bytes.</param>
        /// <returns><c>true</c> if XXXX, <c>false</c> otherwise.</returns>
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetDiskFreeSpaceEx(string lpDirectoryNameout, out ulong lpFreeBytesAvailable, out ulong lpTotalNumberOfBytes, out ulong lpTotalNumberOfFreeBytes);

        /// <summary>
        /// Gets the type of the file.
        /// </summary>
        /// <param name="file">The file.</param>
        /// <returns>FileType.</returns>
        public FileType GetFileType(string file)
        {
            FileType FileType = FileType.Other;

            if (!string.IsNullOrEmpty(file))
            {
                string extension = System.IO.Path.GetExtension(file);
                string mime = MimeTypes.GetFileType(extension);

                //switch where mime contains any value of types
                switch (types.FirstOrDefault<string>(s => mime.Contains(s)))
                {
                    case "image":
                        FileType = FileType.Image;
                        break;
                    case "video":
                        FileType = FileType.Video;
                        break;
                    case "audio":
                        FileType = FileType.Audio;
                        break;
                    default:
                        FileType = FileType.Other;
                        break;
                }
            }

            return FileType;
        }

        /// <summary>
        /// Determines whether [is file locked] [the specified file path].
        /// </summary>
        /// <param name="filePath">The file path.</param>
        /// <returns><c>true</c> if [is file locked] [the specified file path]; otherwise, <c>false</c>.</returns>
        public bool IsFileLocked(string filePath)
        {
            FileStream stream = null;

            if (string.IsNullOrWhiteSpace(filePath))
                return false;

            try
            {
                FileInfo file = new FileInfo(filePath);
                stream = file.Open(FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException)
            {
                //the file is unavailable because it is:
                //still being written to
                //or being processed by another thread
                //or does not exist (has already been processed)
                return true;
            }
            finally
            {
                //close it
                if (stream != null)
                    stream.Close();
            }

            //file is not locked
            return false;
        }

        /// <summary>
        /// Gets the disk free space.
        /// </summary>
        /// <param name="path">The path.</param>
        /// <returns>System.UInt64.</returns>
        public ulong GetDiskFreeSpace(string path)
        {
            ulong freeBytesAvailable, totalNumberOfBytes, totalNumberOfFreeBytes;

            GetDiskFreeSpaceEx(path, out freeBytesAvailable, out totalNumberOfBytes, out totalNumberOfFreeBytes);

            return freeBytesAvailable;
        }

        /// <summary>
        /// Gets the size in unit.
        /// </summary>
        /// <param name="currentSize">Size of the current.</param>
        /// <param name="convertToUnit">The convert to unit.</param>
        /// <returns>System.String.</returns>
        public string GetSizeInUnit(double currentSize, SizeUnits convertToUnit)
        {
            string convertedSize = "0 Bytes";

            if (currentSize >= 1099511627776.0)
                convertedSize = String.Format("{0:##.##}", currentSize / 1099511627776.0) + " TB";
            if (currentSize >= 1073741824.0)
                convertedSize = String.Format("{0:##.##}", currentSize / 1073741824.0) + " GB";
            else if (currentSize >= 1048576.0)
                convertedSize = String.Format("{0:##.##}", currentSize / 1048576.0) + " MB";
            else if (currentSize >= 1024.0)
                convertedSize = String.Format("{0:##.##}", currentSize / 1024.0) + " KB";
            else if (currentSize > 0 && currentSize < 1024.0)
                convertedSize = currentSize.ToString() + " Bytes";

            return convertedSize;
        }

        /// <summary>
        /// Gets the size in unit.
        /// </summary>
        /// <param name="currentSize">Size of the current.</param>
        /// <returns>System.String.</returns>
        public string GetSizeInUnit(double currentSize)
        {
            return GetSizeInUnit(currentSize, SizeUnits.NearestUnit);
        }

        /// <summary>
        /// Removes the illegal characters.
        /// </summary>
        /// <param name="fileName">Name of the file.</param>
        /// <returns>System.String.</returns>
        public string RemoveIllegalCharacters(string fileName)
        {
            if (!string.IsNullOrWhiteSpace(fileName))
            {
                string regexSearch = new string(Path.GetInvalidFileNameChars()) + new string(Path.GetInvalidPathChars());

                var regex = new System.Text.RegularExpressions.Regex(string.Format("[{0}]", System.Text.RegularExpressions.Regex.Escape(regexSearch)));

                fileName = regex.Replace(fileName, "");
            }

            return fileName;
        }
    }
}
