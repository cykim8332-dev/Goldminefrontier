using System;
using System.IO;

namespace GoldMineFrontier.Save
{
    /// <summary>
    /// The save file on the device (STEP 108 — developer decision: one save, plus the one before it as a backup). Writing never harms
    /// the last good save: the new text goes to <see cref="TempName"/> first and is read back and checked; only then the save file
    /// becomes <see cref="BackupName"/> and the temporary file becomes <see cref="FileName"/>. If anything fails on the way, the
    /// old file (or its backup) is still there. Reading takes the save file and falls back to the backup when it is missing or broken.
    /// (안전한 저장 파일: 임시 파일에 쓰기 → 다시 읽어 검사 → 이전 파일은 백업 → 교체, 읽기는 저장 파일 → 백업 순서)
    /// </summary>
    public sealed class SaveFileStore
    {
        public const string FileName = "save.json";
        public const string BackupName = "save.bak";
        public const string TempName = "save.tmp";
        public const string BrokenName = "save.broken.json";
        public const string BrokenBackupName = "save.broken.bak";

        private readonly ISaveFileIO _io;

        public SaveFileStore(string folder, ISaveFileIO io = null)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                throw new ArgumentException("A save folder is needed.", nameof(folder));
            }
            Folder = folder;
            _io = io ?? new DiskSaveFileIO();
        }

        public string Folder { get; }

        public string MainPath => Path.Combine(Folder, FileName);

        public string BackupPath => Path.Combine(Folder, BackupName);

        public string TempPath => Path.Combine(Folder, TempName);

        public string BrokenPath => Path.Combine(Folder, BrokenName);

        public string BrokenBackupPath => Path.Combine(Folder, BrokenBackupName);

        /// <summary>
        /// Moves the save file and its backup aside (STEP 109 — both could not be loaded) so the next save does not write over them:
        /// save.json → save.broken.json, save.bak → save.broken.bak (older broken copies go). False when a file could not be moved.
        /// </summary>
        public bool TryKeepBrokenAside(out string error)
        {
            try
            {
                if (_io.Exists(MainPath))
                {
                    _io.Delete(BrokenPath);
                    _io.Move(MainPath, BrokenPath);
                }
                if (_io.Exists(BackupPath))
                {
                    _io.Delete(BrokenBackupPath);
                    _io.Move(BackupPath, BrokenBackupPath);
                }
                error = null;
                return true;
            }
            catch (Exception e)
            {
                error = "Could not keep the broken save aside: " + e.Message;
                return false;
            }
        }

        /// <summary>True when there is a save file or a backup to read.</summary>
        public bool HasSave => SafeExists(MainPath) || SafeExists(BackupPath);

        /// <summary>Writes the save text safely. Anything but Success leaves the last good save (and its backup) as they were.</summary>
        public SaveWriteResult TryWrite(string text, out string error)
        {
            if (string.IsNullOrEmpty(text) || !SaveGameSerializer.TryParse(text, out _, out error))
            {
                error = "Nothing good to save" + (string.IsNullOrEmpty(text) ? "." : ": " + ErrorOf(text));
                return SaveWriteResult.NoData;
            }
            try
            {
                _io.EnsureFolder(Folder);
                _io.WriteAllText(TempPath, text);
            }
            catch (Exception e)
            {
                DropTemp();
                error = "Could not write the new save: " + e.Message;
                return SaveWriteResult.WriteFailed;
            }
            string back;
            try
            {
                back = _io.ReadAllText(TempPath);
            }
            catch (Exception e)
            {
                DropTemp();
                error = "Could not read the new save back: " + e.Message;
                return SaveWriteResult.VerifyFailed;
            }
            string parseError = null;
            if (back != text || !SaveGameSerializer.TryParse(back, out _, out parseError))
            {
                DropTemp();
                error = "The new save did not read back the same" + (back == text ? ": " + parseError : ".");
                return SaveWriteResult.VerifyFailed;
            }
            try
            {
                if (_io.Exists(MainPath))
                {
                    if (IsGoodSave(MainPath))
                    {
                        // the good save becomes the backup (the older backup goes)
                        _io.Delete(BackupPath);
                        _io.Move(MainPath, BackupPath);
                    }
                    else
                    {
                        _io.Delete(MainPath); // a broken save file never pushes out a good backup
                    }
                }
                _io.Move(TempPath, MainPath);
            }
            catch (Exception e)
            {
                error = "Could not put the new save in place: " + e.Message;
                return SaveWriteResult.ReplaceFailed;
            }
            error = null;
            return SaveWriteResult.Success;
        }

        /// <summary>Reads one of the two files and checks its form. False when it is missing or broken.</summary>
        public bool TryRead(SaveReadSource source, out string text, out SaveFileData file, out string error)
        {
            text = null;
            file = null;
            string path = source == SaveReadSource.Main ? MainPath : source == SaveReadSource.Backup ? BackupPath : null;
            if (path == null)
            {
                error = "No such save file.";
                return false;
            }
            try
            {
                if (!_io.Exists(path))
                {
                    error = (source == SaveReadSource.Main ? "No save file." : "No backup file.");
                    return false;
                }
                text = _io.ReadAllText(path);
            }
            catch (Exception e)
            {
                text = null;
                error = "Could not read " + Path.GetFileName(path) + ": " + e.Message;
                return false;
            }
            if (!SaveGameSerializer.TryParse(text, out file, out string parseError))
            {
                error = Path.GetFileName(path) + " is broken: " + parseError;
                text = null;
                return false;
            }
            error = null;
            return true;
        }

        /// <summary>Reads the save file, or the backup when the save file is missing or broken.</summary>
        public bool TryReadBest(out string text, out SaveFileData file, out SaveReadSource source, out string error)
        {
            if (TryRead(SaveReadSource.Main, out text, out file, out string mainError))
            {
                source = SaveReadSource.Main;
                error = null;
                return true;
            }
            if (TryRead(SaveReadSource.Backup, out text, out file, out string backupError))
            {
                source = SaveReadSource.Backup;
                error = null;
                return true;
            }
            source = SaveReadSource.None;
            error = mainError + " " + backupError;
            return false;
        }

        private bool IsGoodSave(string path)
        {
            try
            {
                return SaveGameSerializer.TryParse(_io.ReadAllText(path), out _, out _);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private bool SafeExists(string path)
        {
            try
            {
                return _io.Exists(path);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private void DropTemp()
        {
            try
            {
                _io.Delete(TempPath);
            }
            catch (Exception)
            {
                // nothing more to do: a left temporary file is never read
            }
        }

        private static string ErrorOf(string text) => SaveGameSerializer.TryParse(text, out _, out string error) ? "" : error;
    }
}
