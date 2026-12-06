namespace WorkOS.Core.Auth.Dto;

public record LoginRequestDto(string Email, string Password, string DeviceName);

public record LoginResponseDto(string Token, string Name);
