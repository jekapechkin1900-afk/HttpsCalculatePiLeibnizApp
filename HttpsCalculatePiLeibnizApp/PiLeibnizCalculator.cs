using System.Numerics;

namespace HttpsCalculatePiLeibnizApp;

public static class PiLeibnizCalculator
{
	public static string CalculatePiLeibniz(int digits)
	{
		int extraDigits = 10;
		int scaleFactor = digits + extraDigits;
		BigInteger scale = BigInteger.Pow(10, scaleFactor);

		BigInteger piScaled = 4 * (4 * Arctan(5, scale) - Arctan(239, scale));

		string piStr = piScaled.ToString();
		string result = string.Concat(piStr.AsSpan(0, 1), ".", piStr.AsSpan(1));

		if (result.Length > digits + 2)
		{
			return result[..(digits + 2)];
		}
		return result;
	}

	private static BigInteger Arctan(int inverseX, BigInteger scale)
	{
		BigInteger xSquared = new(inverseX * inverseX);
		int i = 3;

		BigInteger currentTerm = scale / inverseX;
		BigInteger totalSum = currentTerm;

		while (true)
		{
			currentTerm /= xSquared;

			if (currentTerm == 0) break;

			BigInteger termWithDenominator = currentTerm / i;


			if (i % 4 == 3)
				totalSum -= termWithDenominator;
			else
				totalSum += termWithDenominator;

			i += 2;
		}

		return totalSum;
	}
}
