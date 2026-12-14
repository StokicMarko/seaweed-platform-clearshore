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

    public static readonly IIconType Check = new TablerIcon(
        "<path d=\"M5 12l5 5l10 -10\" />",
        false);

    public static readonly IIconType X = new TablerIcon(
        "<path d=\"M18 6l-12 12\" />" +
        "<path d=\"M6 6l12 12\" />",
        false);

    public static readonly IIconType ArrowBackUp = new TablerIcon(
        "<path d=\"M9 14l-4 -4l4 -4\" />" +
        "<path d=\"M5 10h11a4 4 0 1 1 0 8h-1\" />",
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

    public static readonly IIconType ClipboardCheck = new TablerIcon(
        "<path d=\"M9 5h-2a2 2 0 0 0 -2 2v12a2 2 0 0 0 2 2h10a2 2 0 0 0 2 -2v-12a2 2 0 0 0 -2 -2h-2\" />" +
        "<path d=\"M9 5a2 2 0 0 1 2 -2h2a2 2 0 0 1 2 2a2 2 0 0 1 -2 2h-2a2 2 0 0 1 -2 -2\" />" +
        "<path d=\"M9 14l2 2l4 -4\" />",
        false);

    public static readonly IIconType FileText = new TablerIcon(
        "<path d=\"M14 3v4a1 1 0 0 0 1 1h4\" />" +
        "<path d=\"M17 21h-10a2 2 0 0 1 -2 -2v-14a2 2 0 0 1 2 -2h7l5 5v11a2 2 0 0 1 -2 2\" />" +
        "<path d=\"M9 9l1 0\" />" +
        "<path d=\"M9 13l6 0\" />" +
        "<path d=\"M9 17l6 0\" />",
        false);

    public static readonly IIconType News = new TablerIcon(
        "<path d=\"M16 6h3a1 1 0 0 1 1 1v11a2 2 0 0 1 -4 0v-13a1 1 0 0 0 -1 -1h-10a1 1 0 0 0 -1 1v12a3 3 0 0 0 3 3h11\" />" +
        "<path d=\"M8 8l4 0\" />" +
        "<path d=\"M8 12l4 0\" />" +
        "<path d=\"M8 16l4 0\" />",
        false);

    public static readonly IIconType Photo = new TablerIcon(
        "<path d=\"M15 8h.01\" />" +
        "<path d=\"M3 6a3 3 0 0 1 3 -3h12a3 3 0 0 1 3 3v12a3 3 0 0 1 -3 3h-12a3 3 0 0 1 -3 -3v-12\" />" +
        "<path d=\"M3 16l5 -5c.928 -.893 2.072 -.893 3 0l5 5\" />" +
        "<path d=\"M14 14l1 -1c.928 -.893 2.072 -.893 3 0l3 3\" />",
        false);

    public static readonly IIconType Map = new TablerIcon(
        "<path d=\"M3 7l6 -3l6 3l6 -3v13l-6 3l-6 -3l-6 3v-13\" />" +
        "<path d=\"M9 4v13\" />" +
        "<path d=\"M15 7v13\" />",
        false);

    public static readonly IIconType PlusMinus = new TablerIcon(
        "<path d=\"M4 7h6\" />" +
        "<path d=\"M7 4v6\" />" +
        "<path d=\"M20 18h-6\" />" +
        "<path d=\"M5 19l14 -14\" />",
        false);

    public static readonly IIconType Settings = new TablerIcon(
        "<path d=\"M10.325 4.317c.426 -1.756 2.924 -1.756 3.35 0a1.724 1.724 0 0 0 2.573 1.066c1.543 -.94 3.31 .826 2.37 2.37a1.724 1.724 0 0 0 1.065 2.572c1.756 .426 1.756 2.924 0 3.35a1.724 1.724 0 0 0 -1.066 2.573c.94 1.543 -.826 3.31 -2.37 2.37a1.724 1.724 0 0 0 -2.572 1.065c-.426 1.756 -2.924 1.756 -3.35 0a1.724 1.724 0 0 0 -2.573 -1.066c-1.543 .94 -3.31 -.826 -2.37 -2.37a1.724 1.724 0 0 0 -1.065 -2.572c-1.756 -.426 -1.756 -2.924 0 -3.35a1.724 1.724 0 0 0 1.066 -2.573c-.94 -1.543 .826 -3.31 2.37 -2.37c1 .608 2.296 .07 2.572 -1.065\" />" +
        "<path d=\"M9 12a3 3 0 1 0 6 0a3 3 0 0 0 -6 0\" />",
        false);

    public static readonly IIconType User = new TablerIcon(
        "<path d=\"M8 7a4 4 0 1 0 8 0a4 4 0 0 0 -8 0\" />" +
        "<path d=\"M6 21v-2a4 4 0 0 1 4 -4h4a4 4 0 0 1 4 4v2\" />",
        false);

    public static readonly IIconType UserShield = new TablerIcon(
        "<path d=\"M6 21v-2a4 4 0 0 1 4 -4h2\" />" +
        "<path d=\"M22 16c0 4 -2.5 6 -3.5 6s-3.5 -2 -3.5 -6c1 0 2.5 -.5 3.5 -1.5c1 1 2.5 1.5 3.5 1.5\" />" +
        "<path d=\"M8 7a4 4 0 1 0 8 0a4 4 0 0 0 -8 0\" />",
        false);

    public static readonly IIconType Selector = new TablerIcon(
        "<path d=\"M8 9l4 -4l4 4\" />" +
        "<path d=\"M16 15l-4 4l-4 -4\" />",
        false);

    public static readonly IIconType Turtle = new TablerIcon(
        "<path d=\"M6.33 23.87C6.22 23.76 6.19 23.68 6.19 23.55C6.19 23.23 6.33 22.77 6.57 22.27C6.77 21.85 6.86 21.72 7.24 21.34L7.67 20.91L9.52 20.91C11.29 20.9 12.49 20.86 12.96 20.77L13.18 20.73L13.15 20.94C13.04 21.65 12.5 22.57 11.89 23.06C11.33 23.52 10.65 23.82 9.98 23.9C9.79 23.93 8.92 23.96 8.05 23.98L6.47 24.01L6.33 23.87Z\" />" +
        "<path d=\"M22.97 21.25C21.93 20.94 21.12 20.25 20.67 19.28C20.35 18.62 20.33 18.48 20.31 16.79L20.29 15.28L20.43 14.92C20.76 14.07 20.95 13.13 20.99 12.15L21.01 11.49L21.14 11.51C22.21 11.77 23.15 12.52 23.62 13.52C23.99 14.28 23.97 14.07 23.99 17.75L24 21.04L23.87 21.19C23.69 21.39 23.47 21.41 22.97 21.25Z\" />" +
        "<path d=\"M4.75 19.46C4.47 19.28 4.45 19.2 4.45 17.97C4.45 17.35 4.47 16.46 4.48 15.98L4.51 15.1L6.11 14.51L7.71 13.92L8.9 15.11L10.08 16.29L9.43 17.89L8.78 19.48L7.85 19.51C7.33 19.52 6.46 19.54 5.91 19.54C4.98 19.55 4.89 19.54 4.75 19.46Z\" />" +
        "<path d=\"M10.34 19.41C10.38 19.26 11.43 16.73 11.44 16.72C11.48 16.69 14.7 15.84 14.75 15.84C14.8 15.84 16.43 17.86 16.4 17.88C16.26 18 15.51 18.44 15.12 18.63C13.87 19.24 12.57 19.5 10.84 19.5C10.33 19.5 10.31 19.5 10.34 19.41Z\" />" +
        "<path d=\"M0.13 17.62L-0.01 17.48L0.02 15.88C0.04 15 0.07 14.13 0.1 13.95C0.26 12.76 1.01 11.71 2.09 11.15C2.43 10.97 2.98 10.78 3.16 10.78L3.26 10.78L3.2 11.19C3.15 11.48 3.13 12.28 3.11 13.85C3.1 15.09 3.08 16.15 3.07 16.2C3.04 16.35 2.56 16.85 2.23 17.08C1.84 17.36 1.53 17.51 1.05 17.65C0.5 17.81 0.31 17.8 0.13 17.62Z\" />" +
        "<path d=\"M16.67 15.93C16.23 15.38 15.87 14.9 15.86 14.86C15.83 14.77 16.67 11.63 16.72 11.58C16.74 11.56 17.32 11.51 18 11.47C18.68 11.42 19.32 11.38 19.42 11.36L19.61 11.33L19.58 12.05C19.52 13.47 19.13 14.72 18.37 15.84C18.09 16.27 17.55 16.92 17.49 16.92C17.47 16.92 17.1 16.47 16.67 15.93Z\" />" +
        "<path d=\"M9.88 14.12L8.67 12.91L9.11 11.25C9.36 10.34 9.57 9.58 9.59 9.56C9.62 9.54 10.37 9.33 11.26 9.09L12.89 8.66L13.49 9.22C14.5 10.18 15.38 11.09 15.35 11.16C15.34 11.2 15.14 11.94 14.9 12.82C14.67 13.7 14.46 14.43 14.45 14.44C14.41 14.47 11.21 15.33 11.13 15.33C11.11 15.33 10.54 14.78 9.88 14.12Z\" />" +
        "<path d=\"M4.5 13C4.5 11.42 4.76 10.15 5.32 8.96C5.51 8.56 5.91 7.88 6.07 7.67C6.13 7.59 6.2 7.64 7.16 8.41L8.19 9.24L8.12 9.5C7.77 10.87 7.31 12.54 7.28 12.57C7.24 12.6 4.58 13.59 4.53 13.59C4.51 13.59 4.5 13.32 4.5 13Z\" />" +
        "<path d=\"M15.15 8.89L13.86 7.61L14.03 6.17C14.12 5.38 14.2 4.72 14.22 4.7C14.26 4.66 15.07 4.96 15.53 5.19C16.97 5.91 18.08 7.03 18.82 8.48C19.04 8.93 19.36 9.76 19.36 9.91C19.36 9.95 19.03 9.99 18.13 10.05C17.45 10.09 16.79 10.14 16.66 10.15L16.43 10.18L15.15 8.89Z\" />" +
        "<path d=\"M8.13 7.39C7.57 6.93 7.1 6.55 7.09 6.52C7.08 6.5 7.22 6.35 7.4 6.19C8.73 5.05 10.46 4.41 12.25 4.41C12.79 4.41 12.8 4.41 12.79 4.51C12.79 4.57 12.72 5.21 12.64 5.95C12.54 6.81 12.47 7.29 12.43 7.31C12.39 7.33 11.67 7.53 10.81 7.76C9.96 7.99 9.24 8.18 9.21 8.19C9.18 8.2 8.7 7.84 8.13 7.39Z\" />" +
        "<path d=\"M19.55 6.93C18.9 5.94 17.88 4.95 16.93 4.36C16.8 4.28 16.69 4.2 16.69 4.19C16.69 4.18 16.8 4.05 16.93 3.91C17.47 3.29 18.1 2.39 18.6 1.52C18.98 0.86 19.58 0.36 20.25 0.14C20.73 -0.02 21.48 -0.02 21.96 0.13C22.85 0.41 23.59 1.14 23.87 2.04C23.95 2.3 23.98 2.48 23.98 2.88C23.97 3.52 23.85 3.94 23.52 4.44C23.22 4.89 22.9 5.16 22.26 5.53C21.61 5.9 20.79 6.48 20.24 6.96C20.01 7.15 19.82 7.31 19.82 7.31C19.81 7.31 19.69 7.14 19.55 6.93Z\" />" +
        "<path d=\"M5.74 3.65C4.85 3.52 3.94 3 3.4 2.31C3.11 1.95 2.84 1.41 2.72 0.98C2.58 0.48 2.59 0.35 2.78 0.16L2.94 0L6.08 0C9.45 0 9.52 0.01 10.12 0.25C10.74 0.5 11.32 0.95 11.75 1.51C11.97 1.81 12.33 2.51 12.41 2.82L12.46 3L12.08 3C11.23 3 10.3 3.17 9.34 3.49L8.72 3.7L7.37 3.7C6.63 3.69 5.9 3.67 5.74 3.65Z\" />",
        true);
}
