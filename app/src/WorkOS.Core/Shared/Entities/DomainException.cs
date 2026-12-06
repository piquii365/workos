namespace WorkOS.Core.Shared.Entities;

/// <summary>A business rule was broken. The message is written for the user.</summary>
public class DomainException(string message) : Exception(message);
