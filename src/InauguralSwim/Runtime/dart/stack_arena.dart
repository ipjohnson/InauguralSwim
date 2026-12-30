// The feature stack_arena of InauguralSwim's runtime: the arena that stackalloc lowers to.
import 'dart:typed_data';

/// What stackalloc lowers to: one list per element type that calls take zeroed runs from and give back in order, so
/// a call allocates nothing. A run that does not fit starts a longer list, and the runs handed out before it stay in
/// the old one, which their callers still hold. An isolate has its own. A run is zeroed with setRange from a list of
/// zeros, which copies memory, because fillRange is a loop in Dart. The lists of zeros keep their length, and a run
/// longer than one is zeroed in pieces.
final class StackArena {
	Uint16List u16 = Uint16List(1024);
	int u16Top = 0;
	Int32List i32 = Int32List(1024);
	int i32Top = 0;
	Uint8List u8 = Uint8List(1024);
	int u8Top = 0;
	Float64List f64 = Float64List(1024);
	int f64Top = 0;

	static const int _zerosLength = 1024;
	final Uint16List _u16Zeros = Uint16List(_zerosLength);
	final Int32List _i32Zeros = Int32List(_zerosLength);
	final Uint8List _u8Zeros = Uint8List(_zerosLength);
	final Float64List _f64Zeros = Float64List(_zerosLength);

	int allocU16(int count) {
		if (u16Top + count > u16.length) {
			u16 = Uint16List(u16.length * 2 > count ? u16.length * 2 : count);
			u16Top = 0;
		}
		final offset = u16Top;
		final end = offset + count;
		u16Top = end;
		var start = offset;
		for (; end - start > _zerosLength; start += _zerosLength) {
			u16.setRange(start, start + _zerosLength, _u16Zeros);
		}
		u16.setRange(start, end, _u16Zeros);
		return offset;
	}

	void freeU16(Uint16List array, int offset) {
		if (identical(array, u16)) {
			u16Top = offset;
		}
	}

	int allocI32(int count) {
		if (i32Top + count > i32.length) {
			i32 = Int32List(i32.length * 2 > count ? i32.length * 2 : count);
			i32Top = 0;
		}
		final offset = i32Top;
		final end = offset + count;
		i32Top = end;
		var start = offset;
		for (; end - start > _zerosLength; start += _zerosLength) {
			i32.setRange(start, start + _zerosLength, _i32Zeros);
		}
		i32.setRange(start, end, _i32Zeros);
		return offset;
	}

	void freeI32(Int32List array, int offset) {
		if (identical(array, i32)) {
			i32Top = offset;
		}
	}

	int allocU8(int count) {
		if (u8Top + count > u8.length) {
			u8 = Uint8List(u8.length * 2 > count ? u8.length * 2 : count);
			u8Top = 0;
		}
		final offset = u8Top;
		final end = offset + count;
		u8Top = end;
		var start = offset;
		for (; end - start > _zerosLength; start += _zerosLength) {
			u8.setRange(start, start + _zerosLength, _u8Zeros);
		}
		u8.setRange(start, end, _u8Zeros);
		return offset;
	}

	void freeU8(Uint8List array, int offset) {
		if (identical(array, u8)) {
			u8Top = offset;
		}
	}

	int allocF64(int count) {
		if (f64Top + count > f64.length) {
			f64 = Float64List(f64.length * 2 > count ? f64.length * 2 : count);
			f64Top = 0;
		}
		final offset = f64Top;
		final end = offset + count;
		f64Top = end;
		var start = offset;
		for (; end - start > _zerosLength; start += _zerosLength) {
			f64.setRange(start, start + _zerosLength, _f64Zeros);
		}
		f64.setRange(start, end, _f64Zeros);
		return offset;
	}

	void freeF64(Float64List array, int offset) {
		if (identical(array, f64)) {
			f64Top = offset;
		}
	}
}

final StackArena stack = StackArena();
