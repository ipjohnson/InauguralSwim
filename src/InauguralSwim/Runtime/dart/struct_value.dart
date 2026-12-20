// The feature struct_value of InauguralSwim's runtime: the copy of a value of a type parameter that may hold a struct.

/// A struct that is not readonly that a type parameter may hold, which generic code tells from another object, as it
/// does not know its type.
abstract interface class StructValue {
  StructValue copy();
}

/// A copy of a value of a type parameter, as C# copies a struct: of a struct its copy, and of anything else the value.
T copyValue<T>(T value) => value is StructValue ? value.copy() as T : value;

/// Copies a run of one list into another, or within one list as memmove does, with a copy of each struct.
void copyValues<T>(List<T> source, int sourceOffset, List<T> target, int targetOffset, int count) {
  if (identical(source, target) && sourceOffset < targetOffset) {
    for (var i = count - 1; i >= 0; i--) {
      target[targetOffset + i] = copyValue(source[sourceOffset + i]);
    }
    return;
  }
  for (var i = 0; i < count; i++) {
    target[targetOffset + i] = copyValue(source[sourceOffset + i]);
  }
}
