using TabBlazor;

namespace Dashboard.Components.Shared;

public static class DashboardIcons
{
    public static readonly IIconType Refresh = new TablerIcon(
        "<path d=\"M20 11a8.1 8.1 0 0 0 -15.5 -2m-.5 -4v4h4\" />" +
        "<path d=\"M4 13a8.1 8.1 0 0 0 15.5 2m.5 4v-4h-4\" />",
        false);

    public static readonly IIconType ArrowLeft = new TablerIcon(
        "<path d=\"M5 12l14 0\" />" +
        "<path d=\"M5 12l6 6\" />" +
        "<path d=\"M5 12l6 -6\" />",
        false);
}
