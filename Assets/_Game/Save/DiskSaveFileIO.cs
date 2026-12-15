using System.IO;
using System.Text;

namespace GoldMineFrontier.Save
{
    /// <summary>The real files on the device (STEP 108): UTF-8 without a byte order mark, flushed to the disk. (실제 파일 사용)</summary>
    public sealed class DiskSaveFileIO : ISaveFileIO
    {
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        public bool Exists(string path) => File.Exists(path);

        public string ReadAllText(string path) => File.ReadAllText(path, Utf8);

        public void WriteAllText(string path, string text)
        {
            using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                byte[] bytes = Utf8.GetBytes(text ?? "");
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
        }

        public void Move(string from, string to) => File.Move(from, to);

        public void Delete(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        public void EnsureFolder(string folder) => Directory.CreateDirectory(folder);
    }
}
