using System;
using System.Collections.Generic;
using System.IO;
using GoldMineFrontier.Core;
using GoldMineFrontier.Save;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 108: the save file is written safely — temporary file, read back and checked, the good save becomes the backup, then the
    /// new file takes its place. A failure at any point leaves the last good save; a missing or broken save file is read from the
    /// backup. (안전한 저장: 중간 실패에도 이전 정상 저장 유지, 망가지면 백업에서 읽기)
    /// </summary>
    public class SaveFileStoreTests
    {
        private const string Folder = "/saves";

        /// <summary>Files in memory; each action can be made to fail.</summary>
        private sealed class MemoryIO : ISaveFileIO
        {
            public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
            public bool FailWrite;
            public bool FailRead;
            public bool FailMove;
            public bool CutWrite; // writes only half the text, like a power cut
            public string FailMoveTo;

            public bool Exists(string path) => Files.ContainsKey(path);

            public string ReadAllText(string path)
            {
                if (FailRead) throw new IOException("read failed");
                if (!Files.TryGetValue(path, out string text)) throw new FileNotFoundException(path);
                return text;
            }

            public void WriteAllText(string path, string text)
            {
                if (FailWrite) throw new IOException("disk full");
                Files[path] = CutWrite ? text.Substring(0, text.Length / 2) : text;
            }

            public void Move(string from, string to)
            {
                if (FailMove && (FailMoveTo == null || to == FailMoveTo)) throw new IOException("move failed");
                if (Files.ContainsKey(to)) throw new IOException("target exists");
                Files[to] = Files[from];
                Files.Remove(from);
            }

            public void Delete(string path) => Files.Remove(path);

            public void EnsureFolder(string folder) { }
        }

        private MemoryIO _io;
        private SaveFileStore _store;

        [SetUp]
        public void SetUp()
        {
            _io = new MemoryIO();
            _store = new SaveFileStore(Folder, _io);
        }

        private static string SaveText(int ids)
        {
            var generator = new IdGenerator();
            for (int i = 0; i < ids; i++)
            {
                generator.Next(EntityKind.Worker);
            }
            string text = SaveGameSerializer.TrySerialize(new ISaveable[] { generator }, out string error);
            Assert.IsNotNull(text, error);
            return text;
        }

        private string Main => _io.Files.TryGetValue(_store.MainPath, out string t) ? t : null;

        private string Backup => _io.Files.TryGetValue(_store.BackupPath, out string t) ? t : null;

        [Test]
        public void Write_FirstSave_ThenSecondKeepsTheFirstAsBackup()
        {
            string one = SaveText(1);
            string two = SaveText(2);
            Assert.IsFalse(_store.HasSave);
            Assert.AreEqual(SaveWriteResult.Success, _store.TryWrite(one, out string error), error);
            Assert.AreEqual(one, Main);
            Assert.IsNull(Backup);
            Assert.AreEqual(SaveWriteResult.Success, _store.TryWrite(two, out error), error);
            Assert.AreEqual(two, Main);
            Assert.AreEqual(one, Backup, "the save before is the backup");
            Assert.IsFalse(_io.Exists(_store.TempPath), "no temporary file is left");
            Assert.AreEqual(SaveWriteResult.Success, _store.TryWrite(SaveText(3), out error), error);
            Assert.AreEqual(two, Backup, "only one backup: the oldest goes");
            Assert.IsTrue(_store.HasSave);
        }

        [Test]
        public void Write_FailingAtAnyPoint_KeepsTheLastGoodSave()
        {
            string one = SaveText(1);
            string two = SaveText(2);
            Assert.AreEqual(SaveWriteResult.Success, _store.TryWrite(one, out _));
            Assert.AreEqual(SaveWriteResult.Success, _store.TryWrite(two, out _));
            string three = SaveText(3);

            _io.FailWrite = true;
            Assert.AreEqual(SaveWriteResult.WriteFailed, _store.TryWrite(three, out string error));
            StringAssert.Contains("disk full", error);
            Assert.AreEqual(two, Main);
            Assert.AreEqual(one, Backup);
            _io.FailWrite = false;

            _io.CutWrite = true;
            Assert.AreEqual(SaveWriteResult.VerifyFailed, _store.TryWrite(three, out _), "half written");
            Assert.AreEqual(two, Main);
            Assert.IsFalse(_io.Exists(_store.TempPath));
            _io.CutWrite = false;

            _io.FailRead = true;
            Assert.AreEqual(SaveWriteResult.VerifyFailed, _store.TryWrite(three, out _), "cannot read back");
            _io.FailRead = false;
            Assert.AreEqual(two, Main);

            _io.FailMove = true;
            _io.FailMoveTo = _store.MainPath; // the good save already became the backup, then the last move fails
            Assert.AreEqual(SaveWriteResult.ReplaceFailed, _store.TryWrite(three, out _));
            Assert.IsNull(Main);
            Assert.AreEqual(two, Backup, "the last good save is the backup now");
            Assert.IsTrue(_store.TryReadBest(out string text, out _, out SaveReadSource source, out error), error);
            Assert.AreEqual(SaveReadSource.Backup, source);
            Assert.AreEqual(two, text, "the last good save can be read back");

            _io.FailMove = false;
            Assert.AreEqual(SaveWriteResult.Success, _store.TryWrite(three, out error), error);
            Assert.AreEqual(three, Main);
            Assert.AreEqual(two, Backup, "a missing save file does not push out the backup");
        }

        [Test]
        public void Write_BadText_IsRefused()
        {
            Assert.AreEqual(SaveWriteResult.NoData, _store.TryWrite(null, out _));
            Assert.AreEqual(SaveWriteResult.NoData, _store.TryWrite("{broken", out _));
            Assert.AreEqual(0, _io.Files.Count);
        }

        [Test]
        public void Write_OverABrokenSaveFile_KeepsTheGoodBackup()
        {
            string one = SaveText(1);
            Assert.AreEqual(SaveWriteResult.Success, _store.TryWrite(one, out _));
            Assert.AreEqual(SaveWriteResult.Success, _store.TryWrite(SaveText(2), out _));
            _io.Files[_store.MainPath] = "{garbage";
            string three = SaveText(3);
            Assert.AreEqual(SaveWriteResult.Success, _store.TryWrite(three, out string error), error);
            Assert.AreEqual(three, Main);
            Assert.AreEqual(one, Backup, "the broken file never becomes the backup");
        }

        [Test]
        public void Read_BrokenOrMissingSaveFile_FallsBackToTheBackup()
        {
            string one = SaveText(1);
            string two = SaveText(2);
            Assert.IsFalse(_store.TryReadBest(out _, out _, out SaveReadSource source, out string error), "nothing saved yet");
            Assert.AreEqual(SaveReadSource.None, source);
            Assert.IsNotNull(error);

            _store.TryWrite(one, out _);
            _store.TryWrite(two, out _);
            Assert.IsTrue(_store.TryReadBest(out string text, out SaveFileData file, out source, out error), error);
            Assert.AreEqual(SaveReadSource.Main, source);
            Assert.AreEqual(two, text);
            Assert.AreEqual(1, file.sections.Count);

            _io.Files[_store.MainPath] = two.Substring(0, 40);
            Assert.IsTrue(_store.TryReadBest(out text, out _, out source, out error), error);
            Assert.AreEqual(SaveReadSource.Backup, source);
            Assert.AreEqual(one, text);

            _io.Files.Remove(_store.MainPath);
            Assert.IsTrue(_store.TryReadBest(out text, out _, out source, out _));
            Assert.AreEqual(SaveReadSource.Backup, source);

            _io.Files[_store.BackupPath] = "";
            Assert.IsFalse(_store.TryReadBest(out text, out _, out source, out error), "both broken");
            Assert.IsNull(text);
            Assert.AreEqual(SaveReadSource.None, source);
        }

        [Test]
        public void RealDisk_WriteAndReadBack()
        {
            string folder = Path.Combine(Path.GetTempPath(), "gmf_store_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new SaveFileStore(folder);
                string one = SaveText(1);
                string two = SaveText(2);
                Assert.AreEqual(SaveWriteResult.Success, store.TryWrite(one, out string error), error);
                Assert.AreEqual(SaveWriteResult.Success, store.TryWrite(two, out error), error);
                Assert.AreEqual(two, File.ReadAllText(store.MainPath));
                Assert.AreEqual(one, File.ReadAllText(store.BackupPath));
                Assert.IsFalse(File.Exists(store.TempPath));
                Assert.IsTrue(store.TryReadBest(out string text, out _, out SaveReadSource source, out error), error);
                Assert.AreEqual(SaveReadSource.Main, source);
                Assert.AreEqual(two, text);
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }
        }

        [Test]
        public void KeepBrokenAside_MovesBothFiles_AndANewSaveStartsClean()
        {
            _io.Files[_store.MainPath] = "broken one";
            _io.Files[_store.BackupPath] = "broken two";
            _io.Files[_store.BrokenPath] = "older broken";
            Assert.IsTrue(_store.TryKeepBrokenAside(out string error), error);
            Assert.IsFalse(_store.HasSave);
            Assert.AreEqual("broken one", _io.Files[_store.BrokenPath], "the older broken copy goes");
            Assert.AreEqual("broken two", _io.Files[_store.BrokenBackupPath]);
            string one = SaveText(1);
            Assert.AreEqual(SaveWriteResult.Success, _store.TryWrite(one, out error), error);
            Assert.AreEqual(one, Main);
            Assert.IsNull(Backup);
            Assert.AreEqual("broken one", _io.Files[_store.BrokenPath]);

            _io.FailMove = true;
            Assert.IsFalse(_store.TryKeepBrokenAside(out error));
            Assert.IsNotNull(error);
        }

        [Test]
        public void Store_NeedsAFolder()
        {
            Assert.Throws<ArgumentException>(() => new SaveFileStore(" "));
        }
    }
}
