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
        /// <summary>Префикс из FolderController ELMA. В ключах слово douments пишется без c.</summary>
        internal const string PortletPrefix = "douments_portlet_grid_";
        /// <summary>Вместо GUID пользователь вводит instanceid портлета на странице.</summary>
        internal const string PortletTemplate = PortletPrefix + "GUID";
        /// <summary>Число байтов в строке выгрузки. Кратно трём, чтобы знак <c>=</c> появлялся только в конце Base64.</summary>
        private const int BytesPerRow = 12000;
        /// <summary>Полный ключ записи при выборе по ключу.</summary>
        private readonly string key;
        /// <summary>Проверенный числовой идентификатор записи в формате SQL.</summary>
        private readonly string id;
        /// <summary>Маска ключа для чтения нескольких записей одного владельца.</summary>
        private readonly string pattern;
        /// <summary>В GridId указан знак процента для поиска по LIKE.</summary>
        internal bool IsMask => pattern != null;
        /// <summary>Подпись записи для формы и имени файла.</summary>
        internal string Description { get; }
        /// <summary>Распознаёт общую настройку по окончанию ключа.</summary>
        internal bool Shared => key != null && (key.EndsWith("/elma_all", StringComparison.Ordinal) ||
                                                key.EndsWith("/elma", StringComparison.Ordinal));

        /// <summary>Проверяет ID или формирует ключ либо маску из GridId и владельца.</summary>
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
                string grid = NormalizeGridId(address);
                if (grid.Length == 0) throw new ArgumentException("Введите GridId.");
                string owner = Owner(mode, login);
                Description = grid + "/" + owner;
                key = Provider + Description;
                if (grid.Contains("%"))
                    pattern = Provider + EscapeLike(grid) + "/" + EscapeLike(owner).Replace("%", "!%");
            }
            if (string.IsNullOrWhiteSpace(key) || key.Any(char.IsControl))
                throw new ArgumentException("Укажите один полный Key без переносов строк.");
        }

        /// <summary>Приводит GUID экземпляра к формату ELMA и сохраняет суффикс грида.</summary>
        private static string NormalizeGridId(string address)
        {
            string grid = address.Trim().Replace('/', '_');
            if (!grid.StartsWith(PortletPrefix, StringComparison.Ordinal) || grid.Contains("%"))
                return grid;

            string value = grid.Substring(PortletPrefix.Length).Trim();
            if (Guid.TryParse(value, out Guid instanceId))
                return PortletPrefix + instanceId;
            if (value.Length > 36 && Guid.TryParseExact(value.Substring(0, 36), "D", out instanceId))
                return PortletPrefix + instanceId + value.Substring(36);

            throw new ArgumentException("Вместо GUID вставьте instanceid портлета или выберите вариант с %.");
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

        /// <summary>Оставляет в GridId только один специальный символ LIKE — процент.</summary>
        private static string EscapeLike(string value) => value.Replace("!", "!!").Replace("_", "!_");

        /// <summary>Отбирает ключи по точному значению или по маске с указанием владельца.</summary>
        private string Matches => IsMask ? "\"Key\" LIKE " + Literal(pattern) + " ESCAPE '!'"
                                         : "\"Key\" = " + Literal(key);

        /// <summary>Формирует условие выбора одной строки. При повторном ключе подзапрос завершится ошибкой.</summary>
        private string Where => id != null ? "WHERE id = " + id :
            "WHERE id = (SELECT id FROM blobstoreholder\r\n" +
            "            WHERE " + Matches + ")";

        /// <summary>Ищет портлет по GUID, гриды по маске или все ключи выбранного владельца.</summary>
        internal static string ListKeys(TargetMode mode, string login, string grid = "")
        {
            string filter = "";
            string fields = "";
            if (mode != TargetMode.Id && mode != TargetMode.Key)
            {
                bool portlet = grid.TrimStart().StartsWith(PortletPrefix, StringComparison.Ordinal);
                var search = new GridSql(mode, portlet || grid.Contains("%") ? grid : "%", login);
                filter = "  AND " + search.Matches + "\r\n";
                if (portlet)
                    fields = $", substring(\"Key\" from '{PortletPrefix}([0-9a-fA-F-]{{36}})') AS instance_id";
            }
            return $"SELECT id, \"Key\", octet_length(bigdata) AS bytes{fields}\r\n" +
                   "FROM blobstoreholder\r\nWHERE bigdata IS NOT NULL\r\n" + filter + "ORDER BY id DESC;";
        }

        /// <summary>Выгружает Base64 частями. При поиске по маске группирует части по ID записи.</summary>
        internal string Select()
        {
            string fields = IsMask ? "id, \"Key\", pos, " : "";
            string where = IsMask ? "WHERE " + Matches : Where;
            string order = IsMask ? "id DESC, pos" : "pos";
            return $"SELECT {fields}translate(encode(substring(bigdata FROM pos FOR {BytesPerRow}), 'base64'), E'\\r\\n', '') AS base64\r\n" +
                   "FROM blobstoreholder\r\n" +
                   $"CROSS JOIN LATERAL generate_series(1, octet_length(bigdata), {BytesPerRow}) AS part(pos)\r\n" +
                   where + "\r\nORDER BY " + order + ";";
        }

        /// <summary>Обновляет только одну запись по точному ключу или ID, в том числе при откате.</summary>
        internal string Update(byte[] data)
        {
            if (IsMask)
                throw new ArgumentException("Для обновления или отката укажите ID записи, полный Key или точный GridId.");
            return "UPDATE blobstoreholder\r\n" +
                   "SET bigdata = decode('" + Convert.ToBase64String(data) + "', 'base64')\r\n" +
                   Where + "\r\nRETURNING id;";
        }
    }
}
