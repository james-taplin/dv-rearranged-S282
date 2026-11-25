using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO;
using System.Text;
using System.Globalization;

namespace Dummiesman {
	public class CharWordReader {
		public char[] word;
		public int wordSize;
		public bool endReached;

		private StreamReader reader;
		private int bufferSize;
		private char[] buffer;
		
		public char currentChar;
		private int currentPosition = 0;
		private int maxPosition = 0;

		public CharWordReader(StreamReader reader, int bufferSize) {
			this.reader = reader;
			this.bufferSize = bufferSize;

			this.buffer = new char[this.bufferSize];
			this.word = new char[this.bufferSize];

			this.MoveNext();
		}

		public void SkipWhitespaces() {
			while (char.IsWhiteSpace(this.currentChar)) {
				this.MoveNext();
			}
		}

		public void SkipWhitespaces(out bool newLinePassed) {
			newLinePassed = false;
			while (char.IsWhiteSpace(this.currentChar)) {
				if (this.currentChar == '\r' || this.currentChar == '\n') {
					newLinePassed = true;
				}
				this.MoveNext();
			}
		}

		public void SkipUntilNewLine() {
			while (this.currentChar != char.MinValue && this.currentChar != '\n' && this.currentChar != '\r') {
				this.MoveNext();
			}
			this.SkipNewLineSymbols();
		}

		public void ReadUntilWhiteSpace() {
			this.wordSize = 0;
			while (this.currentChar != char.MinValue && char.IsWhiteSpace(this.currentChar) == false) {
				if (this.wordSize >= this.word.Length) throw new InvalidDataException("OBJ token exceeds reader capacity.");
				this.word[this.wordSize] = this.currentChar;
				this.wordSize++;
				this.MoveNext();
			}
		}

		public void ReadUntilNewLine() {
			this.wordSize = 0;
			while (this.currentChar != char.MinValue && this.currentChar != '\n' && this.currentChar != '\r') {
				if (this.wordSize >= this.word.Length) throw new InvalidDataException("OBJ line exceeds reader capacity.");
				this.word[this.wordSize] = this.currentChar;
				this.wordSize++;
				this.MoveNext();
			}
			this.SkipNewLineSymbols();
		}

		public bool Is(string other) {
			if (other.Length != this.wordSize) {
				return false;
			}

			for (int i=0; i<this.wordSize; i++) {
				if (this.word[i] != other[i]) {
					return false;
				}
			}

			return true;
		}
        public string GetString(int startIndex = 0) {
            if (startIndex >= this.wordSize) {
                return string.Empty;
            }
            return new string(this.word, startIndex, this.wordSize - startIndex);
        }
		
		public Vector3 ReadVector() {
			this.SkipWhitespaces();
			float x = this.ReadFloat();
			this.SkipWhitespaces();
			float y = this.ReadFloat();
			this.SkipWhitespaces(out var newLinePassed);
			float z = 0f;
			if (newLinePassed == false) {
				z = this.ReadFloat();
			}
			return new Vector3(x, y, z);
		}

		public int ReadInt() {
			int result = 0;
			bool isNegative = this.currentChar == '-';
			if (isNegative == true) {
				this.MoveNext();
			}
			
			while (this.currentChar >= '0' && this.currentChar <= '9') {
				var digit = this.currentChar - '0';
				result = result * 10 + digit;
				this.MoveNext();
			}

			return (isNegative == true) ? -result : result;
		}

		public float ReadFloat() {
			// OBJ numbers are invariant, complete whitespace-delimited tokens.
			// Parsing the exponent independently of a decimal point also prevents
			// an unconsumed sign/exponent from corrupting the next coordinate.
			this.ReadUntilWhiteSpace();
			var token = this.GetString();
			// Nexus report, 25 Nov 2026: the bundled AssetStudio exporter writes numbers in
			// the PC's regional format, so comma-decimal locales export "0,03668255". Tokens
			// are whitespace-delimited, so a lone comma can only be that decimal separator.
			// This also reads exports already cached in the mod's assets folder.
			if (token.IndexOf('.') < 0 && token.IndexOf(',') >= 0 && token.IndexOf(',') == token.LastIndexOf(','))
				token = token.Replace(',', '.');
			if (!float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ||
				float.IsNaN(value) || float.IsInfinity(value))
				throw new InvalidDataException("Invalid OBJ number: " + token);
			return value;
		}

		private void SkipNewLineSymbols() {
			while (this.currentChar == '\n' || this.currentChar == '\r') {
				this.MoveNext();
			}
		}

		public void MoveNext() {
			this.currentPosition++;
			if (this.currentPosition >= this.maxPosition) {
				if (this.reader.EndOfStream == true) {
					this.currentChar = char.MinValue;
					this.endReached = true;
					return;
				}

				this.currentPosition = 0;
				this.maxPosition = this.reader.Read(this.buffer, 0, this.bufferSize);
			}
			this.currentChar = this.buffer[this.currentPosition];
		}
	}
}
