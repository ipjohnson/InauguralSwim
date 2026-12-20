import 'package:stm_layout_probe/probe.dart';

void main() {
  for (final line in LayoutProbe.lines()) {
    print(line);
  }
}
