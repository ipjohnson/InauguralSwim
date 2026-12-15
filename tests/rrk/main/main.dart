import 'package:rrk_probe/probe.dart';

void main() {
  for (var i = 0; i < TranspileProbe.Count; i++) {
    print('$i ${TranspileProbe.run(i)}');
  }
}
