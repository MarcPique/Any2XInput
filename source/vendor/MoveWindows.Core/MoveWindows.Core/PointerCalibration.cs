using System;
using System.Collections.Generic;
using System.Linq;

namespace MoveWindows.Core;

public sealed record PointerCalibration
{
	public int SchemaVersion { get; init; } = 1;

	public double XFromYaw { get; init; }

	public double XFromPitch { get; init; }

	public double XOffset { get; init; }

	public double YFromYaw { get; init; }

	public double YFromPitch { get; init; }

	public double YOffset { get; init; }

	public int SampleCount { get; init; }

	public DateTimeOffset CalibratedAt { get; init; } = DateTimeOffset.UtcNow;

	public bool IsValid
	{
		get
		{
			if (SampleCount >= 6)
			{
				return new double[6] { XFromYaw, XFromPitch, XOffset, YFromYaw, YFromPitch, YOffset }.All(double.IsFinite);
			}
			return false;
		}
	}

	public (double X, double Y) Map(double yawDegrees, double pitchDegrees)
	{
		return (X: Math.Clamp(XFromYaw * yawDegrees + XFromPitch * pitchDegrees + XOffset, 0.0, 1.0), Y: Math.Clamp(YFromYaw * yawDegrees + YFromPitch * pitchDegrees + YOffset, 0.0, 1.0));
	}

	public static PointerCalibration Fit(IReadOnlyList<PointerCalibrationSample> samples)
	{
		ArgumentNullException.ThrowIfNull(samples, "samples");
		if (samples.Count < 6)
		{
			throw new ArgumentException("At least six pointer samples are required.", "samples");
		}
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		double num4 = 0.0;
		double num5 = 0.0;
		double num6 = 0.0;
		double num7 = 0.0;
		double num8 = 0.0;
		double num9 = 0.0;
		double num10 = 0.0;
		double num11 = 0.0;
		foreach (PointerCalibrationSample sample in samples)
		{
			bool flag = !double.IsFinite(sample.YawDegrees) || !double.IsFinite(sample.PitchDegrees);
			if (!flag)
			{
				double normalizedX = sample.NormalizedX;
				bool flag2 = ((normalizedX < 0.0 || normalizedX > 1.0) ? true : false);
				flag = flag2;
			}
			bool flag3 = flag;
			if (!flag3)
			{
				double normalizedX = sample.NormalizedY;
				bool flag2 = ((normalizedX < 0.0 || normalizedX > 1.0) ? true : false);
				flag3 = flag2;
			}
			if (flag3)
			{
				throw new ArgumentException("Pointer samples contain an invalid value.", "samples");
			}
			num += sample.YawDegrees * sample.YawDegrees;
			num2 += sample.YawDegrees * sample.PitchDegrees;
			num3 += sample.YawDegrees;
			num4 += sample.PitchDegrees * sample.PitchDegrees;
			num5 += sample.PitchDegrees;
			num6 += sample.NormalizedX * sample.YawDegrees;
			num7 += sample.NormalizedX * sample.PitchDegrees;
			num8 += sample.NormalizedX;
			num9 += sample.NormalizedY * sample.YawDegrees;
			num10 += sample.NormalizedY * sample.PitchDegrees;
			num11 += sample.NormalizedY;
		}
		double[,] coefficients = new double[3, 3]
		{
			{ num, num2, num3 },
			{ num2, num4, num5 },
			{ num3, num5, samples.Count }
		};
		double[] array = Solve3(coefficients, new double[3] { num6, num7, num8 });
		double[] array2 = Solve3(coefficients, new double[3] { num9, num10, num11 });
		return new PointerCalibration
		{
			XFromYaw = array[0],
			XFromPitch = array[1],
			XOffset = array[2],
			YFromYaw = array2[0],
			YFromPitch = array2[1],
			YOffset = array2[2],
			SampleCount = samples.Count,
			CalibratedAt = DateTimeOffset.UtcNow
		};
	}

	private static double[] Solve3(double[,] coefficients, double[] right)
	{
		double[,] array = new double[3, 4];
		for (int i = 0; i < 3; i++)
		{
			for (int j = 0; j < 3; j++)
			{
				array[i, j] = coefficients[i, j];
			}
			array[i, 3] = right[i];
		}
		for (int k = 0; k < 3; k++)
		{
			int num = k;
			for (int l = k + 1; l < 3; l++)
			{
				if (Math.Abs(array[l, k]) > Math.Abs(array[num, k]))
				{
					num = l;
				}
			}
			if (Math.Abs(array[num, k]) < 1E-09)
			{
				throw new InvalidOperationException("The aiming samples do not span enough horizontal and vertical movement. Repeat the calibration and point precisely at every target.");
			}
			if (num != k)
			{
				for (int m = k; m < 4; m++)
				{
					ref double reference = ref array[k, m];
					ref double reference2 = ref array[num, m];
					double num2 = array[num, m];
					double num3 = array[k, m];
					reference = num2;
					reference2 = num3;
				}
			}
			double num4 = array[k, k];
			for (int n = k; n < 4; n++)
			{
				array[k, n] /= num4;
			}
			for (int num5 = 0; num5 < 3; num5++)
			{
				if (num5 != k)
				{
					double num6 = array[num5, k];
					for (int num7 = k; num7 < 4; num7++)
					{
						array[num5, num7] -= num6 * array[k, num7];
					}
				}
			}
		}
		return new double[3]
		{
			array[0, 3],
			array[1, 3],
			array[2, 3]
		};
	}
}
