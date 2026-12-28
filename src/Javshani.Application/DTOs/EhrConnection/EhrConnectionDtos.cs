namespace Javshani.Application.DTOs.EhrConnection;

/// <summary>პაროლი არასდროს ბრუნდება, მხოლოდ ის, არის თუ არა შენახული.</summary>
public record EhrConnectionDto(string? UserName, bool HasPassword, DateTime? UpdatedAt, string? UpdatedByName);

/// <summary>ცარიელი Password ტოვებს შენახულს, თუ UserName არ იცვლება.</summary>
public record SaveEhrConnectionRequest(string? UserName, string? Password);
