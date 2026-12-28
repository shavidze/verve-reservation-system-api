namespace Javshani.Application.Interfaces;

public interface ISecretProtector
{
    string Protect(string value);

    /// <summary>აბრუნებს null-ს, თუ მნიშვნელობა ვეღარ იშიფრება (მაგ. გასაღები შეიცვალა).</summary>
    string? Unprotect(string value);
}
