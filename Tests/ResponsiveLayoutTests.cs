using CrossPlatformUI;

namespace Z2Randomizer.Tests;

[TestClass]
public class ResponsiveLayoutTests
{
    [TestMethod]
    [DataRow(320, 568, true, true)]
    [DataRow(390, 844, true, true)]
    [DataRow(844, 390, true, true)]
    [DataRow(768, 1024, true, false)]
    [DataRow(1024, 420, true, false)]
    [DataRow(720, 400, false, false)]
    public void PhoneLayoutUsesAvailableSpaceAndPreservesDesktopTabs(
        int width, int height, bool isBrowser, bool expected)
    {
        Assert.AreEqual(expected, ResponsiveLayout.UsePhoneLayout(width, height, isBrowser));
    }
}
