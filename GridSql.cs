using System;
using System.Globalization;
using System.Linq;

namespace BlobStoreHolderExplorer
{
    /// <summary>Способ выбора записи. Порядок значений совпадает с пунктами списка на форме.</summary>
    internal enum TargetMode
    {
        /// <summary>Личная настройка с суффиксом <c>/u_</c> и логином.</summary>
        User,
        /// <summary>Шаблон грида с суффиксом <c>/elma</c>.</summary>
        Default,
        /// <summary>Общая настройка с суффиксом <c>/elma_all</c>.</summary>
        AllUsers,
        /// <summary>Поиск по полному значению <c>Key</c> без добавления префикса и владельца.</summary>
        Key,
        /// <summary>Поиск по числовому идентификатору строки.</summary>
        Id
    }

    /// <summary>Формирует запросы для поиска, выгрузки и обновления записей blobstoreholder.</summary>
    internal sealed class GridSql
    {
        /// <summary>Префикс ключей провайдера настроек таблиц ELMA.</summary>
        private const string Provider = "dcb7cb22-3717-4df3-90f2-b9909a5f7c4d";
        /// <summary>Число байтов в строке выгрузки. Кратно трём, чтобы знак <c>=</c> появлялся только в конце Base64.</summary>
        private const int BytesPerRow = 12000;
        /// <summary>Полный ключ записи при выборе по ключу.</summary>
        private readonly string key;
        /// <summary>Проверенный числовой идентификатор записи в формате SQL.</summary>
        private readonly string id;
        /// <summary>Подпись записи для формы и имени файла.</summary>
        internal string Description { get; }
        /// <summary>Распознаёт общую настройку по окончанию ключа.</summary>
        internal bool Shared => key != null && (key.EndsWith("/elma_all", StringComparison.Ordinal) ||
                                                key.EndsWith("/elma", StringComparison.Ordinal));

        /// <summary>Проверяет ID или формирует полный ключ из параметров выбранной записи.</summary>
        internal GridSql(TargetMode mode, string address, string login)
        {
            if (mode == TargetMode.Id)
            {
                if (!long.TryParse(address.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out long number) || number <= 0)
                    throw new ArgumentException("Введите положительный ID записи blobstoreholder.");
                id = number.ToString(CultureInfo.InvariantCulture);
                Description = "id = " + id;
                return;
            }

            if (mode == TargetMode.Key)
            {
                key = address;
                Description = key;
            }
            else
            {
                string grid = address.Trim().Replace('/', '_');
                if (grid.Length == 0) throw new ArgumentException("Введите GridId.");
                Description = grid + "/" + Owner(mode, login);
                key = Provider + Description;
            }
            if (string.IsNullOrWhiteSpace(key) || key.Any(char.IsControl))
                throw new ArgumentException("Укажите один полный Key без переносов строк.");
        }

        /// <summary>Возвращает суффикс ключа для личной настройки, шаблона или общей настройки.</summary>
        private static string Owner(TargetMode mode, string login)
        {
            switch (mode)
            {
                case TargetMode.User:
                    login = login.Trim();
                    if (login.Length == 0 || login.Contains("/") || login.Any(char.IsControl))
                        throw new ArgumentException("Введите логин без префикса u_.");
                    return "u_" + login;
                case TargetMode.Default: return "elma";
                case TargetMode.AllUsers: return "elma_all";
                default: throw new ArgumentOutOfRangeException(nameof(mode));
            }
        }

        /// <summary>Экранирует обратные косые черты и кавычки для строкового литерала PostgreSQL.</summary>
        private static string Literal(string value) =>
            "E'" + value.Replace("\\", "\\\\").Replace("'", "''") + "'";

        /// <summary>Формирует условие выбора одной строки. При повторном ключе подзапрос завершится ошибкой.</summary>
        private string Where => id != null ? "WHERE id = " + id :
            "WHERE id = (SELECT id FROM blobstoreholder\r\n" +
            "            WHERE \"Key\" = " + Literal(key) + ")";

        /// <summary>Формирует запрос для поиска ключей по владельцу или по всей таблице.</summary>
        internal static string ListKeys(TargetMode mode, string login)
        {
            string filter = "";
            if (mode != TargetMode.Id && mode != TargetMode.Key)
            {
                string suffix = Literal("/" + Owner(mode, login));
                filter = "  AND \"Key\" LIKE '" + Provider + "%'\r\n" +
                         "  AND right(\"Key\", length(" + suffix + ")) = " + suffix + "\r\n";
            }
            return "SELECT id, \"Key\", octet_length(bigdata) AS bytes\r\n" +
                   "FROM blobstoreholder\r\nWHERE bigdata IS NOT NULL\r\n" + filter + "ORDER BY id DESC;";
        }

        /// <summary>Строит запрос выгрузки данных выбранной записи упорядоченными порциями Base64.</summary>
        internal string Select() =>
            $"SELECT translate(encode(substring(bigdata FROM pos FOR {BytesPerRow}), 'base64'), E'\\r\\n', '') AS base64\r\n" +
            "FROM blobstoreholder\r\n" +
            $"CROSS JOIN LATERAL generate_series(1, octet_length(bigdata), {BytesPerRow}) AS part(pos)\r\n" +
            Where + "\r\nORDER BY pos;";

        /// <summary>Строит запрос замены двоичных настроек с возвратом идентификатора обновлённой строки.</summary>
        internal string Update(byte[] data) =>
            "UPDATE blobstoreholder\r\n" +
            "SET bigdata = decode('" + Convert.ToBase64String(data) + "', 'base64')\r\n" +
            Where + "\r\nRETURNING id;";
    }
}
