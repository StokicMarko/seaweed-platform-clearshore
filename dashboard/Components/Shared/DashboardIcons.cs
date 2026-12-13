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

    public static readonly IIconType Eye = new TablerIcon(
        "<path d=\"M10 12a2 2 0 1 0 4 0a2 2 0 0 0 -4 0\" />" +
        "<path d=\"M21 12c-2.4 4 -5.4 6 -9 6c-3.6 0 -6.6 -2 -9 -6c2.4 -4 5.4 -6 9 -6c3.6 0 6.6 2 9 6\" />",
        false);

    public static readonly IIconType Edit = new TablerIcon(
        "<path d=\"M7 7h-1a2 2 0 0 0 -2 2v9a2 2 0 0 0 2 2h9a2 2 0 0 0 2 -2v-1\" />" +
        "<path d=\"M20.385 6.585a2.1 2.1 0 0 0 -2.97 -2.97l-8.415 8.385v3h3l8.385 -8.415z\" />" +
        "<path d=\"M16 5l3 3\" />",
        false);

    public static readonly IIconType Trash = new TablerIcon(
        "<path d=\"M4 7l16 0\" />" +
        "<path d=\"M10 11l0 6\" />" +
        "<path d=\"M14 11l0 6\" />" +
        "<path d=\"M5 7l1 12a2 2 0 0 0 2 2h8a2 2 0 0 0 2 -2l1 -12\" />" +
        "<path d=\"M9 7v-3a1 1 0 0 1 1 -1h4a1 1 0 0 1 1 1v3\" />",
        false);

    public static readonly IIconType Send = new TablerIcon(
        "<path d=\"M10 14l11 -11\" />" +
        "<path d=\"M21 3l-6.5 18a.55 .55 0 0 1 -1 0l-3.5 -7l-7 -3.5a.55 .55 0 0 1 0 -1l18 -6.5\" />",
        false);

    public static readonly IIconType Plus = new TablerIcon(
        "<path d=\"M12 5l0 14\" />" +
        "<path d=\"M5 12l14 0\" />",
        false);

    public static readonly IIconType ZoomIn = new TablerIcon(
        "<path d=\"M3 10a7 7 0 1 0 14 0a7 7 0 1 0 -14 0\" />" +
        "<path d=\"M7 10l6 0\" />" +
        "<path d=\"M10 7l0 6\" />" +
        "<path d=\"M21 21l-6 -6\" />",
        false);

    public static readonly IIconType ZoomOut = new TablerIcon(
        "<path d=\"M3 10a7 7 0 1 0 14 0a7 7 0 1 0 -14 0\" />" +
        "<path d=\"M7 10l6 0\" />" +
        "<path d=\"M21 21l-6 -6\" />",
        false);

    public static readonly IIconType Play = new TablerIcon(
        "<path d=\"M7 4v16l13 -8z\" />",
        false);

    public static readonly IIconType Pause = new TablerIcon(
        "<path d=\"M6 6a1 1 0 0 1 1 -1h2a1 1 0 0 1 1 1v12a1 1 0 0 1 -1 1h-2a1 1 0 0 1 -1 -1z\" />" +
        "<path d=\"M14 6a1 1 0 0 1 1 -1h2a1 1 0 0 1 1 1v12a1 1 0 0 1 -1 1h-2a1 1 0 0 1 -1 -1z\" />",
        false);

    public static readonly IIconType Maximize = new TablerIcon(
        "<path d=\"M4 8v-2a2 2 0 0 1 2 -2h2\" />" +
        "<path d=\"M4 16v2a2 2 0 0 0 2 2h2\" />" +
        "<path d=\"M16 4h2a2 2 0 0 1 2 2v2\" />" +
        "<path d=\"M16 20h2a2 2 0 0 0 2 -2v-2\" />",
        false);

    public static readonly IIconType Minimize = new TablerIcon(
        "<path d=\"M15 19v-2a2 2 0 0 1 2 -2h2\" />" +
        "<path d=\"M15 5v2a2 2 0 0 0 2 2h2\" />" +
        "<path d=\"M5 15h2a2 2 0 0 1 2 2v2\" />" +
        "<path d=\"M5 9h2a2 2 0 0 0 2 -2v-2\" />",
        false);

    public static readonly IIconType Box = new TablerIcon(
        "<path d=\"M12 3l8 4.5l0 9l-8 4.5l-8 -4.5l0 -9l8 -4.5\" />" +
        "<path d=\"M12 12l8 -4.5\" />" +
        "<path d=\"M12 12l0 9\" />" +
        "<path d=\"M12 12l-8 -4.5\" />",
        false);

    public static readonly IIconType ExternalLink = new TablerIcon(
        "<path d=\"M12 6h-6a2 2 0 0 0 -2 2v10a2 2 0 0 0 2 2h10a2 2 0 0 0 2 -2v-6\" />" +
        "<path d=\"M11 13l9 -9\" />" +
        "<path d=\"M15 4h5v5\" />",
        false);

    public static readonly IIconType AlertCircle = new TablerIcon(
        "<path d=\"M3 12a9 9 0 1 0 18 0a9 9 0 0 0 -18 0\" />" +
        "<path d=\"M12 8v4\" />" +
        "<path d=\"M12 16h.01\" />",
        false);

    public static readonly IIconType CircleCheck = new TablerIcon(
        "<path d=\"M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0\" />" +
        "<path d=\"M9 12l2 2l4 -4\" />",
        false);
}
