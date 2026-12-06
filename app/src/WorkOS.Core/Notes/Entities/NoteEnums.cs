namespace WorkOS.Core.Notes.Entities;

public enum NoteKind { Quick, Meeting, Idea, Reference }

public enum NoteStatus { Open, Triaged, Archived }

public enum NoteItemKind { Action, Promise, Question, Decision, Info }

public enum NoteItemStatus { Open, BecameTask, BecamePromise, Filed, Dismissed, Answered }
