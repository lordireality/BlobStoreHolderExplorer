using System;
using System.IO;
using System.Text;

namespace BlobStoreHolderExplorer
{
    /// <summary>Преобразует двоичное значение между Base64, байтами и текстом UTF-8.</summary>
    internal static class BlobValue
    {
        /// <summary>Преобразует UTF-8 без BOM и отклоняет недопустимые последовательности.</summary>
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        /// <summary>Собирает строки столбца Base64, проверяет формат и возвращает двоичное значение допустимого размера.</summary>
        internal static byte[] FromText(string text)
        {
            if (text == null || text.Length == 0) throw new InvalidDataException("Вставьте результат SELECT.");
            if (text.Length > Nrbf.Limit * 2) throw new InvalidDataException("Слишком длинная строка Base64.");

            // И буфер обмена, и одноколоночный CSV могут заключать строки в кавычки.
            var value = new StringBuilder(text.Length);
            using (var reader = new StringReader(text.TrimStart('\uFEFF')))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    line = line.Trim().Trim('"').Trim();
                    if (value.Length == 0 && line.Equals("base64", StringComparison.OrdinalIgnoreCase)) continue;
                    foreach (char ch in line)
                        if (!char.IsWhiteSpace(ch)) value.Append(ch);
                }
            }
            if (value.Length == 0) throw new InvalidDataException("Вставьте все строки столбца base64.");
            string encoded = value.ToString();
            if (encoded.Contains("...") || encoded.Contains("…") || encoded.Length % 4 != 0)
                throw Truncated(encoded.Length);
            try
            {
                var bytes = Convert.FromBase64String(encoded);
                if (bytes.Length > Nrbf.Limit) throw new InvalidDataException("Допустимый размер bigdata до 4 МБ.");
                return bytes;
            }
            catch (FormatException ex)
            { throw new InvalidDataException("Ошибка Base64. Скопируйте только столбец base64 без номеров строк и других полей.", ex); }
        }

        /// <summary>Формирует сообщение о вероятной обрезке Base64 с указанием числа полученных знаков.</summary>
        internal static InvalidDataException Truncated(int length) =>
            new InvalidDataException($"Похоже, Base64 обрезан ({length:N0} знаков). Выполните запрос из «Копировать SELECT» и вставьте все строки.");

        /// <summary>Декодирует байты UTF-8 и отклоняет значения с некорректными последовательностями или нулевыми символами.</summary>
        internal static string ReadUtf8(byte[] bytes)
        {
            string value;
            try { value = Utf8.GetString(bytes); }
            catch (DecoderFallbackException)
            { throw new InvalidDataException("Запись не читается как UTF-8. Используйте режим Base64."); }
            if (value.IndexOf('\0') >= 0)
                throw new InvalidDataException("В записи есть нулевые байты. Используйте режим Base64.");
            return value;
        }

        /// <summary>Кодирует текст в UTF-8 после проверки итогового размера в байтах.</summary>
        internal static byte[] WriteUtf8(string text)
        {
            if (Utf8.GetByteCount(text) > Nrbf.Limit)
                throw new InvalidDataException("Допустимый размер bigdata до 4 МБ.");
            return Utf8.GetBytes(text);
        }
    }
}
