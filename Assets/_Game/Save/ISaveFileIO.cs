namespace GoldMineFrontier.Save
{
    /// <summary>
    /// The file actions the save store needs (STEP 108). The game uses <see cref="DiskSaveFileIO"/>; tests put a failing one in its
    /// place to check that a save that breaks halfway never harms the last good file. Every method throws when it fails.
    /// (저장 파일 읽기·쓰기·옮기기·지우기 약속 — 테스트에서 실패를 흉내 내기 위해)
    /// </summary>
    public interface ISaveFileIO
    {
        bool Exists(string path);

        string ReadAllText(string path);

        /// <summary>Writes the whole text and makes sure it is on the disk before returning.</summary>
        void WriteAllText(string path, string text);

        /// <summary>Moves a file to a path where no file is.</summary>
        void Move(string from, string to);

        void Delete(string path);

        void EnsureFolder(string folder);
    }
}
