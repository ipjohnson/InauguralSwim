# The test runs

[ReindeerRenderingKernel](https://github.com/ipjohnson/ReindeerRenderingKernal) and
[SplashTheMusical](https://github.com/ipjohnson/SplashTheMusical) are the two test targets. CI fetches each from its own
repository at its own pinned commit.

- The job `rrk` transpiles ReindeerRenderingKernel's layout engine, samples and probe, type-checks the TypeScript with
  tsc, and runs the probe on every target against .NET.
- The job `stm` transpiles SplashTheMusical's layout project and its probe, checks each target with tsc, dart analyze
  and javac, and runs the probe on every target against .NET. It transpiles SplashTheMusical's main project and a probe
  that renders a diagram of each type, checks the TypeScript with tsc and the Dart with dart analyze, and holds each SVG
  that node and Dart give to .NET's.

[`tests/rrk/run.sh`](https://github.com/ipjohnson/InauguralSwim/blob/main/tests/rrk/run.sh) and
[`tests/stm/run.sh`](https://github.com/ipjohnson/InauguralSwim/blob/main/tests/stm/run.sh) do the same runs on a
laptop, and each takes a commit or a branch to run another commit than its pin. The pins are
[`tests/rrk/commit.txt`](https://github.com/ipjohnson/InauguralSwim/blob/main/tests/rrk/commit.txt) and
[`tests/stm/commit.txt`](https://github.com/ipjohnson/InauguralSwim/blob/main/tests/stm/commit.txt).

The workflow [Mains](https://github.com/ipjohnson/InauguralSwim/blob/main/.github/workflows/mains.yml) runs daily at
the main of each repository. A failing run means the transpiler or a pin is behind that main.
