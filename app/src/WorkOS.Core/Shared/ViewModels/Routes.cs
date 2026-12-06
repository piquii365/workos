namespace WorkOS.Core.Shared.ViewModels;

/// <summary>Route names shared by ViewModels and the App's Shell, so a typo can't split them.</summary>
public static class Routes
{
    public const string Login = "//login";
    public const string Today = "//main/today";
    public const string TaskDetail = "taskdetail";
    public const string NoteEditor = "note";
    public const string Triage = "triage";
    public const string Promises = "promises";
    public const string OpenLoops = "openloops";

    public const string TaskIdArg = "TaskId";
    public const string NoteIdArg = "NoteId";
    public const string NoteKindArg = "Kind";
}
