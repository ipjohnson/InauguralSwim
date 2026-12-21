import 'package:stm_app_probe/probe.dart';

void main() {
  for (final line in AppProbe.lines()) {
    print(line);
  }
}
