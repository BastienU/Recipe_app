using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using RecipeApp.Api.Data;

namespace RecipeApp.Api.Services;

public class InviteCodeGenerator(AppDbContext db)
{
	// No 0/O, 1/I/L: the code is meant to be read aloud or typed by hand
	private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
	private const int Length = 8;

	/// <summary>
	/// Generates a random invite code that no household uses yet.
	/// </summary>
	public async Task<string> GenerateUniqueAsync()
	{
		string code;
		do
			code = RandomNumberGenerator.GetString(Alphabet, Length);
		while (await db.Households.AnyAsync(h => h.InviteCode == code));
		return code;
	}

	/// <summary>
	/// Puts a typed code in the stored format ("abcd efgh" -> "ABCDEFGH").
	/// </summary>
	public static string Normalize(string code)
	{
		return code.Trim().ToUpperInvariant().Replace(" ", "").Replace("-", "");
	}
}
