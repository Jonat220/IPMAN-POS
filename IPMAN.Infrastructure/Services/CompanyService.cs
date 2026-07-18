using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using IPMAN.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net.Mail;

namespace IPMAN.Infrastructure.Services;

public class CompanyService : ICompanyService
{
    private readonly ApplicationDbContext _context;

    public CompanyService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Company?> GetCompanyAsync()
    {
        return await _context.Companies
            .AsNoTracking()
            .FirstOrDefaultAsync();
    }

    public async Task SaveCompanyAsync(Company company)
    {
        ValidateCompany(company);

        string businessName = company.BusinessName.Trim();
        string address = company.Address.Trim();
        string phoneNumber = company.PhoneNumber.Trim();
        string email = company.Email.Trim();
        string tinNumber = company.TinNumber.Trim();
        string vatNumber = company.VatNumber.Trim();
        string receiptFooter = company.ReceiptFooter.Trim();

        var existing =
            await _context.Companies.FirstOrDefaultAsync();

        if (existing == null)
        {
            company.BusinessName = businessName;
            company.Address = address;
            company.PhoneNumber = phoneNumber;
            company.Email = email;
            company.TinNumber = tinNumber;
            company.VatNumber = vatNumber;
            company.ReceiptFooter = receiptFooter;
            company.CreatedAt = DateTime.Now;

            await _context.Companies.AddAsync(company);
        }
        else
        {
            existing.BusinessName = businessName;
            existing.Address = address;
            existing.PhoneNumber = phoneNumber;
            existing.Email = email;
            existing.TinNumber = tinNumber;
            existing.VatNumber = vatNumber;
            existing.ReceiptFooter = receiptFooter;
            existing.LogoPath = company.LogoPath;
        }

        await _context.SaveChangesAsync();
    }

    private static void ValidateCompany(Company company)
    {
        ArgumentNullException.ThrowIfNull(company);

        string businessName =
            company.BusinessName?.Trim() ?? string.Empty;

        string address =
            company.Address?.Trim() ?? string.Empty;

        string phoneNumber =
            company.PhoneNumber?.Trim() ?? string.Empty;

        string email =
            company.Email?.Trim() ?? string.Empty;

        string tinNumber =
            company.TinNumber?.Trim() ?? string.Empty;

        string vatNumber =
            company.VatNumber?.Trim() ?? string.Empty;

        string receiptFooter =
            company.ReceiptFooter?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(businessName))
        {
            throw new InvalidOperationException(
                "Business name is required.");
        }

        if (businessName.Length < 2 ||
            businessName.Length > 150)
        {
            throw new InvalidOperationException(
                "Business name must contain between 2 and 150 characters.");
        }

        if (string.IsNullOrWhiteSpace(address))
        {
            throw new InvalidOperationException(
                "Business address is required.");
        }

        if (address.Length > 300)
        {
            throw new InvalidOperationException(
                "Business address cannot exceed 300 characters.");
        }

        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            throw new InvalidOperationException(
                "Phone number is required.");
        }

        if (!IsValidPhoneNumber(phoneNumber))
        {
            throw new InvalidOperationException(
                "Enter a valid phone number.");
        }

        if (!string.IsNullOrWhiteSpace(email) &&
            !IsValidEmail(email))
        {
            throw new InvalidOperationException(
                "Enter a valid email address.");
        }

        if (email.Length > 150)
        {
            throw new InvalidOperationException(
                "Email address cannot exceed 150 characters.");
        }

        if (tinNumber.Length > 50)
        {
            throw new InvalidOperationException(
                "TIN number cannot exceed 50 characters.");
        }

        if (vatNumber.Length > 50)
        {
            throw new InvalidOperationException(
                "VAT number cannot exceed 50 characters.");
        }

        if (receiptFooter.Length > 300)
        {
            throw new InvalidOperationException(
                "Receipt footer cannot exceed 300 characters.");
        }
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var address = new MailAddress(email);

            return string.Equals(
                address.Address,
                email,
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static bool IsValidPhoneNumber(string phoneNumber)
    {
        string normalized = new(
            phoneNumber
                .Where(character =>
                    !char.IsWhiteSpace(character) &&
                    character != '-' &&
                    character != '(' &&
                    character != ')')
                .ToArray());

        if (normalized.StartsWith("+"))
        {
            normalized = normalized[1..];
        }

        return normalized.Length is >= 7 and <= 15 &&
               normalized.All(char.IsDigit);
    }
}