import 'package:stm_bench/bench.dart';

void main() {
  for (final part in <BenchPart>[FlowchartLexerPart(), DagrePart(), CosePart(), JsNumberPart(), SvgWriterPart()]) {
    print(Bench.line(part, 1000));
  }
}
