namespace Civitas.Id.Sweden.Internal;

/// <summary>
///     Luhn checksum calculator for Swedish ID numbers.
///     Operates on the 9-digit core (YYMMDDXXX) to produce the 10th check digit.
/// </summary>
internal static class SwedishLuhnAlgorithm
{
    /// <summary>The digits that the check digit is computed from.</summary>
    private const int BodyLength = 9;

    /// <summary>
    ///     Computes the Luhn check digit for a 9-character all-digit input.
    /// </summary>
    /// <param name="nineDigits">The first 9 digits of a Swedish 10-digit ID number.</param>
    /// <returns>The check digit (0-9) that completes the 10-digit number.</returns>
    /// <exception cref="ArgumentException">When the input is not exactly 9 digits.</exception>
    public static int ComputeCheckDigit(ReadOnlySpan<char> nineDigits)
    {
        if (nineDigits.Length != BodyLength)
            throw new ArgumentException("Input must be exactly 9 digits.", nameof(nineDigits));
        return IsAllDigits(nineDigits)
            ? CheckDigitOf(nineDigits)
            : throw new ArgumentException("Input must contain only digits.", nameof(nineDigits));
    }

    /// <summary>
    ///     Validates a 10-character all-digit input where the last digit is the Luhn checksum.
    /// </summary>
    /// <param name="tenDigits">A 10-digit Swedish ID number.</param>
    /// <returns><c>true</c> if the checksum matches; <c>false</c> otherwise (including wrong length or non-digit characters).</returns>
    public static bool IsValid(ReadOnlySpan<char> tenDigits)
    {
        return tenDigits.Length == BodyLength + 1 &&
               IsAllDigits(tenDigits) &&
               CheckDigitOf(tenDigits[..BodyLength]) == tenDigits[BodyLength] - '0';
    }

    private static bool IsAllDigits(ReadOnlySpan<char> text) => !text.ContainsAnyExceptInRange('0', '9');

    /// <summary>The check digit of a body that the caller has checked is <see cref="BodyLength" /> digits.</summary>
    private static int CheckDigitOf(ReadOnlySpan<char> body)
    {
        var sum = 0;
        for (var i = 0; i < body.Length; i++)
        {
            var digit = body[i] - '0';
            // Weights: 2,1,2,1,2,1,2,1,2 (positions 0..8)
            if ((i & 1) == 0)
            {
                digit *= 2;
                if (digit > 9) digit -= 9;
            }

            sum += digit;
        }

        return (10 - sum % 10) % 10;
    }
}
