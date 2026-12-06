// Only entity namespaces go here: every layer may use them.
// Everything else gets an explicit using, so a stray dependency shows up in the file that has it
// (and the architecture tests catch it either way).
global using WorkOS.Core.Inbox.Entities;
global using WorkOS.Core.Notes.Entities;
global using WorkOS.Core.Projects.Entities;
global using WorkOS.Core.Promises.Entities;
global using WorkOS.Core.Shared.Entities;
global using WorkOS.Core.Tasks.Entities;
global using WorkOS.Core.Time.Entities;
// Our TaskStatus, not System.Threading.Tasks.TaskStatus
global using TaskStatus = WorkOS.Core.Tasks.Entities.TaskStatus;
