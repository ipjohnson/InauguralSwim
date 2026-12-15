using ReindeerRenderingKernel.Tests.Transpile.Probe;

for (var index = 0; index < TranspileProbe.Count; index++)
	Console.WriteLine($"{index} {TranspileProbe.Run(index)}");
