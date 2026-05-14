using System.IO;
using System.Text;
using System.Windows;

namespace Consent_Manager.Infrastructure
{
    /// <summary>
    /// Генератор C# классов (моделей) на основе схемы базы данных.
    /// Анализирует таблицы в схеме "KiryakovaPRB" и создаёт файлы .cs в папке Models проекта.
    /// </summary>
    public class ModelGeneration : IDisposable
    {
        // Соответствие типов SQL типам C#
        private readonly Dictionary<string, string> _typeMappings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["integer"] = "int",
            ["serial"] = "int",
            ["bigint"] = "long",
            ["smallint"] = "short",
            ["text"] = "string",
            ["character varying"] = "string",
            ["varchar"] = "string",
            ["json"] = "string",
            ["jsonb"] = "string",
            ["boolean"] = "bool",
            ["date"] = "DateTime",
            ["timestamp"] = "DateTime",
            ["timestamptz"] = "DateTime",
            ["numeric"] = "decimal",
            ["decimal"] = "decimal",
            ["money"] = "decimal",
            ["double precision"] = "double",
            ["real"] = "float",
            ["bytea"] = "byte[]"
        };

        private bool _disposed = false;

        /// <summary>
        /// Запускает генерацию моделей для всех таблиц в схеме.
        /// </summary>
        /// <param name="sqlCommand">SQL-запрос, возвращающий список имён таблиц (обычно SELECT table_name FROM information_schema.tables...)</param>
        public async Task GenerationAsync(string sqlCommand)
        {
            try
            {
                var tables = await Entity.GetTablesAsync(sqlCommand);

                foreach (var table in tables)
                {
                    await GenerateModelForTableAsync(table);
                }

                MessageBox.Show($"Генерация моделей завершена. Создано {tables.Count} моделей.",
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                HandleException(ex);
            }
        }

        /// <summary>
        /// Генерирует C# класс для одной таблицы.
        /// </summary>
        private async Task GenerateModelForTableAsync(string tableName)
        {
            // Запрос метаданных колонок таблицы
            string command = @"
                SELECT column_name, data_type, is_nullable 
                FROM information_schema.columns 
                WHERE table_name = @tableName AND table_schema = 'KiryakovaPRB' 
                ORDER BY ordinal_position";

            var parameters = new[]
            {
                new Npgsql.NpgsqlParameter("@tableName", tableName)
            };

            var columns = await Entity.GetPropertiesAsync(command, parameters);

            if (!columns.Any())
            {
                throw new InvalidOperationException($"Таблица {tableName} не найдена или не содержит колонок");
            }

            var classCode = GenerateClassCode(tableName, columns);
            await SaveModelToFileAsync(tableName, classCode);
        }

        /// <summary>
        /// Формирует текст C# класса на основе имени таблицы и списка колонок.
        /// </summary>
        private string GenerateClassCode(string tableName, List<Tuple<string, string>> columns)
        {
            var sb = new StringBuilder();

            sb.AppendLine("using System;");
            sb.AppendLine("using System.Collections.Generic;");
            sb.AppendLine("using System.ComponentModel.DataAnnotations;");
            sb.AppendLine("using System.ComponentModel.DataAnnotations.Schema;");
            sb.AppendLine();
            sb.AppendLine("namespace Consent_Manager.Models");
            sb.AppendLine("{");
            sb.AppendLine("    /// <summary>");
            sb.AppendLine($"    /// Модель для таблицы {tableName}");
            sb.AppendLine("    /// </summary>");
            sb.AppendLine($"    [Table(\"{tableName}\", Schema = \"KiryakovaPRB\")]");
            sb.AppendLine($"    public class {ToPascalCase(tableName)}");
            sb.AppendLine("    {");

            foreach (var column in columns)
            {
                var propertyName = ToPascalCase(column.Item1);
                var fieldType = ConvertType(column.Item2);
                // ВНИМАНИЕ: is_nullable не используется, поэтому все значимые типы считаются nullable (кроме string)
                // Это потенциальная проблема, но оставлено как в оригинале.
                var isNullable = IsNullableType(column.Item2);

                sb.AppendLine();
                sb.AppendLine("        /// <summary>");
                sb.AppendLine($"        /// {column.Item1}");
                sb.AppendLine("        /// </summary>");

                // Если колонка называется "id" или заканчивается на "_id" – помечаем как [Key]
                if (column.Item1.Equals("id", StringComparison.OrdinalIgnoreCase) ||
                    column.Item1.EndsWith("_id", StringComparison.OrdinalIgnoreCase))
                {
                    sb.AppendLine("        [Key]");
                }

                sb.AppendLine($"        [Column(\"{column.Item1}\")]");
                sb.AppendLine($"        public {fieldType}{(isNullable && fieldType != "string" ? "?" : "")} {propertyName} {{ get; set; }}");
            }

            sb.AppendLine();
            sb.AppendLine("        /// <summary>");
            sb.AppendLine("        /// Конструктор по умолчанию");
            sb.AppendLine("        /// </summary>");
            sb.AppendLine($"        public {ToPascalCase(tableName)}()");
            sb.AppendLine("        {");
            sb.AppendLine("        }");

            sb.AppendLine("    }");
            sb.AppendLine("}");

            return sb.ToString();
        }

        /// <summary>
        /// Сохраняет сгенерированный C# код в файл.
        /// Папка Models создаётся в корне проекта (на три уровня выше от исполняемого файла).
        /// </summary>
        private async Task SaveModelToFileAsync(string tableName, string classCode)
        {
            var modelsDirectory = GetModelsDirectory();
            Directory.CreateDirectory(modelsDirectory);

            var fileName = $"{ToPascalCase(tableName)}.cs";
            var filePath = Path.Combine(modelsDirectory, fileName);

            await File.WriteAllTextAsync(filePath, classCode, Encoding.UTF8);
        }

        /// <summary>
        /// Определяет путь к папке Models относительно исполняемого файла.
        /// </summary>
        private string GetModelsDirectory()
        {
            var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            var projectRoot = Path.GetFullPath(Path.Combine(baseDirectory, @"..\..\.."));
            return Path.Combine(projectRoot, "Models");
        }

        /// <summary>
        /// Преобразует тип SQL в соответствующий тип C#.
        /// Если тип не найден, возвращает "string".
        /// </summary>
        private string ConvertType(string sqlType)
        {
            var baseType = sqlType.Split('(')[0].Trim();

            if (_typeMappings.TryGetValue(baseType, out string? mappedType))
            {
                return mappedType;
            }

            System.Diagnostics.Debug.WriteLine($"Неизвестный тип SQL: {sqlType}, используется string");
            return "string";
        }

        /// <summary>
        /// Определяет, является ли колонка nullable (по наличию подстроки "not null" в типе).
        /// ВНИМАНИЕ: Это упрощённая проверка, не использующая колонку is_nullable.
        /// Оставлено как в оригинале.
        /// </summary>
        private bool IsNullableType(string sqlType)
        {
            return !sqlType.ToLower().Contains("not null");
        }

        /// <summary>
        /// Преобразует snake_case или kebab-case в PascalCase.
        /// </summary>
        private string ToPascalCase(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            var words = input.Split(new[] { '_', ' ', '-' }, StringSplitOptions.RemoveEmptyEntries);
            var result = new StringBuilder();

            foreach (var word in words)
            {
                if (word.Length > 0)
                {
                    result.Append(char.ToUpper(word[0]));
                    if (word.Length > 1)
                        result.Append(word.Substring(1).ToLower());
                }
            }

            return result.ToString();
        }

        private void HandleException(Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Model generation error: {ex}");

            Application.Current?.Dispatcher?.Invoke(() =>
            {
                MessageBox.Show($"Ошибка генерации моделей: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            });
        }

        public void Generation(string sqlCommand)
        {
            GenerationAsync(sqlCommand).GetAwaiter().GetResult();
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed && disposing)
            {
                // Очистка при необходимости
            }
            _disposed = true;
        }
    }
}