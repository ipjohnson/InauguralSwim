import 'dart:io';

import 'package:stm_render_bench/render.dart';

// Each line of the file of cases is a case's name, its path in the corpus and its file, with a tab between them.
void main(List<String> args) {
  for (final line in File(args[0]).readAsLinesSync()) {
    final fields = line.split('\t');
    final source = File(fields[2]).readAsStringSync();
    print(WholeRender.line(fields[0], source, double.parse(args[1]), double.parse(args[2])));
  }
}
