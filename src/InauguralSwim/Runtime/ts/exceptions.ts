// The feature exceptions of InauguralSwim's runtime: System.ArgumentException, System.InvalidOperationException, System.IndexOutOfRangeException, System.Collections.Generic.KeyNotFoundException, System.Text.DecoderFallbackException, System.Text.EncoderFallbackException, System.FormatException, System.IO.InvalidDataException and System.Text.Json.JsonException.

/** The exception of a bad argument, which a catch of ArgumentException catches. */
export class ArgumentException extends Error {}

/** The exception of a call that the object's state does not allow, which a catch of InvalidOperationException catches. */
export class InvalidOperationException extends Error {}

/** The exception of an index past the end, which a catch of IndexOutOfRangeException catches. TypeScript's own arrays throw none. */
export class IndexOutOfRangeException extends Error {}

/** The exception of a key a dictionary does not hold, which a catch of KeyNotFoundException catches. TypeScript's own Map throws none. */
export class KeyNotFoundException extends Error {}

/** The exception of bytes that are not UTF-8, which a catch of DecoderFallbackException or of ArgumentException catches. */
export class DecoderFallbackException extends ArgumentException {}

/** The exception of a lone surrogate that UTF-8 cannot write, which a catch of EncoderFallbackException or of ArgumentException catches. */
export class EncoderFallbackException extends ArgumentException {}

/** The exception of a text that is not of the format a parse reads, which a catch of FormatException catches. */
export class FormatException extends Error {}

/** The exception of data that is not of the format a reader reads, which a catch of InvalidDataException catches. */
export class InvalidDataException extends Error {}

/** The exception of text that is not JSON, or of JSON past a reader's limits, which a catch of JsonException catches. */
export class JsonException extends Error {}
