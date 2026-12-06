namespace WorkOS.Core.Tasks.Entities;

// Only ever add new values at the END: they're stored as numbers on the device.
public enum TaskStatus { Open, InProgress, Waiting, Done, Dropped }

public enum Priority { Low, Normal, High, Urgent }

public enum LinkType { Blocks, Related, WaitingOn }

public enum TaskEventKind
{
    Created, Started, Completed, Reopened, Dropped,
    DueChanged, PlannedStartChanged, LinkAdded, LinkRemoved, ForecastMoved
}
