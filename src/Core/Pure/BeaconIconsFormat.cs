using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace WardensLogistics.Core.Pure
{
    /// <summary>
    /// Ícones dos sinalizadores: qual item aparece em cada sinalizador.
    ///
    /// O sinalizador é identificado pela posição (em decímetros), não pelo id do objeto:
    /// no convidado o jogo não conhece o id dos objetos construídos, mas a posição é a mesma
    /// em todos os computadores. A procura aceita uma pequena diferença (arredondamento).
    ///
    /// Formato do arquivo e da mensagem: "x;y;z;idDoItem/x;y;z;idDoItem/...".
    /// </summary>
    public static class BeaconIconsFormat
    {
        public const int MaxEntries = 2000;
        public const int MaxIdLength = 64;
        /// <summary>Distância (decímetros, por eixo) para considerar a mesma posição.</summary>
        public const int Tolerance = 10;

        public struct Pos : IEquatable<Pos>
        {
            public int X, Y, Z;
            public Pos(int x, int y, int z) { X = x; Y = y; Z = z; }
            public bool Equals(Pos o) => X == o.X && Y == o.Y && Z == o.Z;
            public override bool Equals(object o) => o is Pos p && Equals(p);
            public override int GetHashCode() => (X * 73856093) ^ (Y * 19349663) ^ (Z * 83492791);
            public override string ToString() =>
                X.ToString(CultureInfo.InvariantCulture) + ";" + Y.ToString(CultureInfo.InvariantCulture) + ";" + Z.ToString(CultureInfo.InvariantCulture);
        }

        public static Pos Quantize(float x, float y, float z) =>
            new Pos(Dm(x), Dm(y), Dm(z));

        private static int Dm(float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return 0;
            double d = Math.Round(v * 10.0);
            if (d > int.MaxValue / 2) return int.MaxValue / 2;
            if (d < int.MinValue / 2) return int.MinValue / 2;
            return (int)d;
        }

        /// <summary>Id de item aceitável: letras, dígitos, "_" e "-", até 64 caracteres.</summary>
        public static bool ValidId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > MaxIdLength) return false;
            foreach (char c in id)
                if (!(c < 128 && (char.IsLetterOrDigit(c) || c == '_' || c == '-'))) return false;
            return true;
        }

        public static string Format(IDictionary<Pos, string> icons)
        {
            var sb = new StringBuilder();
            foreach (var pair in icons)
            {
                if (!ValidId(pair.Value)) continue;
                if (sb.Length > 0) sb.Append('/');
                sb.Append(pair.Key.ToString()).Append(';').Append(pair.Value);
            }
            return sb.ToString();
        }

        /// <summary>Lê a lista. Vazia vale. Entradas mal formadas são ignoradas.</summary>
        public static Dictionary<Pos, string> Parse(string text)
        {
            var result = new Dictionary<Pos, string>();
            if (string.IsNullOrEmpty(text)) return result;
            foreach (var entry in text.Split('/'))
            {
                if (result.Count >= MaxEntries) break;
                if (TryParseEntry(entry, out var pos, out var id)) result[pos] = id;
            }
            return result;
        }

        /// <summary>Arquivo válido: vazio, ou ao menos uma entrada boa e nenhuma ruim.</summary>
        public static bool IsValidFile(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return true;
            foreach (var entry in text.Trim().Split('/'))
                if (!TryParseEntry(entry, out _, out _)) return false;
            return true;
        }

        private static bool TryParseEntry(string entry, out Pos pos, out string id)
        {
            pos = default;
            id = null;
            var p = (entry ?? "").Trim().Split(';');
            if (p.Length != 4) return false;
            if (!int.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int x)) return false;
            if (!int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int y)) return false;
            if (!int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int z)) return false;
            if (!ValidId(p[3])) return false;
            pos = new Pos(x, y, z);
            id = p[3];
            return true;
        }

        /// <summary>Posição já guardada mais perto desta, dentro da tolerância.</summary>
        public static bool TryFindNear(IDictionary<Pos, string> icons, Pos at, out Pos found)
        {
            found = default;
            if (icons.ContainsKey(at)) { found = at; return true; }
            long best = long.MaxValue;
            foreach (var key in icons.Keys)
            {
                long dx = key.X - at.X, dy = key.Y - at.Y, dz = key.Z - at.Z;
                if (Math.Abs(dx) > Tolerance || Math.Abs(dy) > Tolerance || Math.Abs(dz) > Tolerance) continue;
                long d = dx * dx + dy * dy + dz * dz;
                if (d < best) { best = d; found = key; }
            }
            return best != long.MaxValue;
        }

        /// <summary>Pedido do convidado: "I|x;y;z|id" (id vazio = tirar o ícone).</summary>
        public static string FormatRequest(Pos at, string id) => "I|" + at + "|" + (id ?? "");

        public static bool TryParseRequest(string message, out Pos at, out string id)
        {
            at = default;
            id = null;
            if (string.IsNullOrEmpty(message)) return false;
            var p = message.Split('|');
            if (p.Length != 3 || p[0] != "I") return false;
            id = p[2];
            if (id.Length > 0 && !ValidId(id)) return false;
            var c = p[1].Split(';');
            if (c.Length != 3) return false;
            if (!int.TryParse(c[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int x)) return false;
            if (!int.TryParse(c[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int y)) return false;
            if (!int.TryParse(c[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int z)) return false;
            at = new Pos(x, y, z);
            return true;
        }
    }
}
