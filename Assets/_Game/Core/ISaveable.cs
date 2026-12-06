namespace GoldMineFrontier.Core
{
    /// <summary>
    /// A system whose state goes into the save file as one section.
    /// The Save module only knows this interface, never the systems themselves (PROJECT_STRUCTURE 4.2).
    /// Restoring is two-phase: every section is validated first, then applied, so a broken file changes nothing.
    /// (저장 대상 시스템의 약속: 구역 이름표·버전, 내용 만들기, 검사, 복원)
    /// </summary>
    public interface ISaveable
    {
        /// <summary>Unique section name, format "module.name" (e.g. core.ids, economy.wallet). Never change after release.</summary>
        string SaveKey { get; }

        /// <summary>Version of this section's layout. Increase it when the saved fields change.</summary>
        int SaveDataVersion { get; }

        /// <summary>Returns this system's current state as JSON.</summary>
        string CaptureJson();

        /// <summary>
        /// Checks saved JSON without changing anything. <paramref name="version"/> may be older than
        /// SaveDataVersion: accept it if you can convert (migrate) it.
        /// </summary>
        bool TryValidateJson(string json, int version, out string error);

        /// <summary>Applies JSON that already passed TryValidateJson.</summary>
        void RestoreJson(string json, int version);

        /// <summary>Called when the save file has no section for this system (e.g. it was added in an update).</summary>
        void ResetToNewGame();
    }
}
