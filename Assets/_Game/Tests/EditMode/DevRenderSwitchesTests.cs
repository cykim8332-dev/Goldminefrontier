using GoldMineFrontier.UI;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>STEP 128 measuring tool: reading the phone's perf.txt "key=value" lines. (개발용 그리기 설정 파일 읽기 테스트)</summary>
    public class DevRenderSwitchesTests
    {
        [Test]
        public void Parse_ReadsKeyValueLines_LowerCaseKeys_SkipsBadLines()
        {
            var v = DevRenderSwitches.Parse("shadowDistance=30\r\nHDR = 0\nrenderScale=0.75\nbloom=yes\nnot a line\n=5\n");
            Assert.AreEqual(3, v.Count);
            Assert.AreEqual(30f, v["shadowdistance"]);
            Assert.AreEqual(0f, v["hdr"]);
            Assert.AreEqual(0.75f, v["renderscale"]);
            Assert.AreEqual(0, DevRenderSwitches.Parse(null).Count);
        }
    }
}
