using GoldMineFrontier.Save;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 109: around every play mode test run the save system is in test mode — no loading of the player's save on start, no
    /// automatic saves, a temporary save folder. (플레이 모드 테스트는 플레이어 저장을 읽거나 쓰지 않음)
    /// </summary>
    [SetUpFixture]
    public class PlayModeSaveGuard
    {
        [OneTimeSetUp]
        public void TurnOn() => SaveSystem.UnderTest = true;

        [OneTimeTearDown]
        public void TurnOff() => SaveSystem.UnderTest = false;
    }
}
