namespace CrossPlatformUI;

public static class ResponsiveLayout
{
    public const double CompactTabStripWidth = 800;
    public const double StackedToolbarWidth = 680;

    public static bool UsePhoneLayout(double width, double height, bool isBrowser) =>
        width < 600 || (isBrowser && width < 1000 && height < 480);
}
