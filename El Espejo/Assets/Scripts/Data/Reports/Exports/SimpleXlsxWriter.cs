
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml;

public static class SimpleXlsxWriter
{
    internal sealed class WorkbookWriteException : IOException
    {
        internal WorkbookWriteException(string message, Exception cause) : base(message, cause) { }
    }

    private static void PublishWorkbook(string filePath, Action<ZipArchive> writeZip)
    {
        string destination = Path.GetFullPath(filePath);
        string temporary = Path.Combine(Path.GetDirectoryName(destination), $".espejo-{Guid.NewGuid():N}.tmp");
        bool ownsTemporary = false;
        string failure = "No se pudo crear el archivo temporal de Excel.";

        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                ownsTemporary = true;
                failure = "No se pudo completar la escritura del libro Excel.";
                using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
                    writeZip(zip);

                stream.Flush(flushToDisk: true);
                if (stream.Length == 0)
                    throw new IOException("El paquete XLSX está vacío.");
            }

            failure = "No se pudo publicar el Excel. Comprueba que la ubicación esté disponible.";
            if (!File.Exists(temporary))
                throw new IOException("El archivo temporal ya no está disponible.");

            // Both names are in the same directory. The two-argument Move rejects an existing destination.
            File.Move(temporary, destination);
            ownsTemporary = false;
        }
        catch (Exception error)
        {
            throw new WorkbookWriteException(failure, error);
        }
        finally
        {
            if (ownsTemporary)
            {
                try
                {
                    File.Delete(temporary);
                }
                catch (Exception cleanup) when (cleanup is IOException || cleanup is UnauthorizedAccessException)
                {
                    UnityEngine.Debug.LogWarning($"No se pudo limpiar el temporal de Excel '{temporary}': {cleanup.Message}");
                }
            }
        }
    }

    private const string SpreadsheetNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    public static void CreateSummaryFile( string filePath, List<ComparisonExportRow> rows)
    {
        if (rows == null || rows.Count != 13)
            throw new ArgumentException( "El resumen debe contener 13 competencias.");

        PublishWorkbook(filePath, zip =>
        {
            AddEntry(zip, "[Content_Types].xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                "</Types>");

            AddEntry(zip, "_rels/.rels",
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
                "</Relationships>");

            AddEntry(zip, "xl/workbook.xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                "<workbook xmlns=\"" + SpreadsheetNs + "\" " +
                "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                "<sheets><sheet name=\"Resumen general\" sheetId=\"1\" r:id=\"rId1\"/></sheets>" +
                "</workbook>");

            AddEntry(zip, "xl/_rels/workbook.xml.rels",
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                "</Relationships>");

            AddEntry(zip, "xl/worksheets/sheet1.xml",
                BuildSummarySheet(rows));
        });
    }


    public static void CreateThreeSheetFile(
        string filePath,
        ExcelWorkbookData workbook)
    {
        if (workbook == null ||
            workbook.summary == null ||
            workbook.managerRows == null ||
            workbook.bossRows == null ||
            workbook.summary.Count != 13 ||
            workbook.managerRows.Count != 65 ||
            workbook.bossRows.Count != 65)
        {
            throw new ArgumentException(
                "El libro contiene datos incompletos."
            );
        }

        PublishWorkbook(filePath, zip =>
        {
            // Tipos de contenido del archivo XLSX.
            AddEntry(zip, "[Content_Types].xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                "<Override PartName=\"/xl/worksheets/sheet2.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                "<Override PartName=\"/xl/worksheets/sheet3.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                "</Types>");

            // Relaciones principales.
            AddEntry(zip, "_rels/.rels",
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
                "</Relationships>");

            // Declaración de las tres hojas.
            AddEntry(zip, "xl/workbook.xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                "<workbook xmlns=\"" + SpreadsheetNs + "\" " +
                "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                "<sheets>" +
                "<sheet name=\"Resumen general\" sheetId=\"1\" r:id=\"rId1\"/>" +
                "<sheet name=\"Autoevaluación\" sheetId=\"2\" r:id=\"rId2\"/>" +
                "<sheet name=\"Evaluación del jefe\" sheetId=\"3\" r:id=\"rId3\"/>" +
                "</sheets></workbook>");

            // Relaciones entre el libro y las hojas.
            AddEntry(zip, "xl/_rels/workbook.xml.rels",
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet2.xml\"/>" +
                "<Relationship Id=\"rId3\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet3.xml\"/>" +
                "</Relationships>");

            // Primera hoja: resumen ya validado.
            AddEntry(zip, "xl/worksheets/sheet1.xml",
                BuildSummarySheet(workbook.summary));

            // Segunda hoja: respuestas del gerente.
            AddEntry(zip, "xl/worksheets/sheet2.xml",
                BuildAssessmentSheet(workbook.managerRows));

            // Tercera hoja: respuestas del jefe.
            AddEntry(zip, "xl/worksheets/sheet3.xml",
                BuildAssessmentSheet(workbook.bossRows));
        });
    }


    private static string BuildAssessmentSheet(
        List<AssessmentExportRow> rows)
    {
        using (MemoryStream memory = new MemoryStream())
        {
            XmlWriterSettings settings = new XmlWriterSettings
            {
                Encoding = new UTF8Encoding(false),
                Indent = true
            };

            using (XmlWriter writer =
                   XmlWriter.Create(memory, settings))
            {
                writer.WriteStartDocument();

                writer.WriteStartElement(
                    "worksheet", SpreadsheetNs);

                writer.WriteStartElement(
                    "sheetData", SpreadsheetNs);

                // Encabezados.
                string[] headers =
                {
                "Competencia ID",
                "Competencia",
                "Pregunta ID",
                "Pregunta",
                "Nivel requerido",
                "Calificación",
                "Evidencia"
            };

                writer.WriteStartElement("row", SpreadsheetNs);
                writer.WriteAttributeString("r", "1");

                for (int i = 0; i < headers.Length; i++)
                {
                    WriteTextCell(
                        writer,
                        ((char)('A' + i)).ToString() + "1",
                        headers[i]);
                }

                writer.WriteEndElement();

                // Respuestas individuales.
                for (int i = 0; i < rows.Count; i++)
                {
                    AssessmentExportRow item = rows[i];

                    if (item == null)
                        throw new ArgumentException(
                            "Se encontró una fila de evaluación nula."
                        );

                    string r = (i + 2).ToString();

                    writer.WriteStartElement(
                        "row", SpreadsheetNs);

                    writer.WriteAttributeString("r", r);

                    WriteTextCell(writer, "A" + r, item.topicID);
                    WriteTextCell(writer, "B" + r, item.topicTitle);
                    WriteTextCell(writer, "C" + r, item.questionID);
                    WriteTextCell(writer, "D" + r, item.questionText);

                    WriteNumberCell(
                        writer, "E" + r, item.requiredLevel);

                    WriteNumberCell(
                        writer, "F" + r, item.score);

                    WriteTextCell(
                        writer, "G" + r, item.evidence);

                    writer.WriteEndElement();
                }

                writer.WriteEndElement(); // sheetData
                writer.WriteEndElement(); // worksheet
                writer.WriteEndDocument();
            }

            return Encoding.UTF8.GetString(memory.ToArray());
        }
    }

    private static string BuildSummarySheet(
        List<ComparisonExportRow> rows)
    {
        using (MemoryStream memory = new MemoryStream())
        {
            XmlWriterSettings settings = new XmlWriterSettings
            {
                Encoding = new UTF8Encoding(false),
                Indent = true
            };

            using (XmlWriter writer =
                   XmlWriter.Create(memory, settings))
            {
                writer.WriteStartDocument();
                writer.WriteStartElement(
                    "worksheet", SpreadsheetNs);
                writer.WriteStartElement(
                    "sheetData", SpreadsheetNs);

                string[] headers =
                {
                    "Competencia ID",
                    "Competencia",
                    "Promedio gerente",
                    "Promedio jefe",
                    "Nivel requerido",
                    "Diferencia gerente",
                    "Diferencia jefe",
                    "Diferencia percepción",
                    "Alineación",
                    "Estado requerido"
                };

                writer.WriteStartElement("row", SpreadsheetNs);
                writer.WriteAttributeString("r", "1");

                for (int i = 0; i < headers.Length; i++)
                {
                    WriteTextCell(
                        writer,
                        (char)('A' + i) + "1",
                        headers[i]);
                }

                writer.WriteEndElement();

                for (int i = 0; i < rows.Count; i++)
                {
                    ComparisonExportRow item = rows[i];
                    int rowNumber = i + 2;
                    string r = rowNumber.ToString();

                    writer.WriteStartElement(
                        "row", SpreadsheetNs);
                    writer.WriteAttributeString("r", r);

                    WriteTextCell(writer, "A" + r, item.topicID);
                    WriteTextCell(writer, "B" + r, item.topicTitle);

                    WriteNumberCell(writer, "C" + r, item.managerAverage);
                    WriteNumberCell(writer, "D" + r, item.bossAverage);
                    WriteNumberCell(writer, "E" + r, item.requiredLevel);

                    WriteNumberCell(writer, "F" + r, item.managerDifference);
                    WriteNumberCell(writer, "G" + r, item.bossDifference);
                    WriteNumberCell(writer, "H" + r, item.perceptionDifference);

                    WriteTextCell(writer, "I" + r, item.perceptionAlignment);
                    WriteTextCell(writer, "J" + r, item.requiredLevelStatus);

                    writer.WriteEndElement();
                }

                writer.WriteEndElement(); // sheetData
                writer.WriteEndElement(); // worksheet
                writer.WriteEndDocument();
            }

            return Encoding.UTF8.GetString(memory.ToArray());
        }
    }

    private static void WriteTextCell(
        XmlWriter writer, string address, string value)
    {
        writer.WriteStartElement("c", SpreadsheetNs);
        writer.WriteAttributeString("r", address);
        writer.WriteAttributeString("t", "inlineStr");

        writer.WriteStartElement("is", SpreadsheetNs);
        writer.WriteElementString(
            "t", SpreadsheetNs, value ?? "");

        writer.WriteEndElement();
        writer.WriteEndElement();
    }

    private static void WriteNumberCell(
        XmlWriter writer, string address, float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
            throw new ArgumentException(
                "El informe contiene un valor numérico inválido."
            );

        writer.WriteStartElement("c", SpreadsheetNs);
        writer.WriteAttributeString("r", address);

        writer.WriteElementString(
            "v", SpreadsheetNs,
            value.ToString(CultureInfo.InvariantCulture));

        writer.WriteEndElement();
    }

    private static void AddEntry(
        ZipArchive zip, string name, string content)
    {
        ZipArchiveEntry entry = zip.CreateEntry(
            name, CompressionLevel.Optimal);

        using (Stream stream = entry.Open())
        using (StreamWriter writer = new StreamWriter(
            stream, new UTF8Encoding(false)))
        {
            writer.Write(content);
        }
    }


    private static string BuildDevelopmentPlanSheet(
        DevelopmentPlanExportData data)
    {
        using (MemoryStream memory = new MemoryStream())
        {
            XmlWriterSettings settings = new XmlWriterSettings
            {
                Encoding = new UTF8Encoding(false),
                Indent = true
            };

            using (XmlWriter writer =
                XmlWriter.Create(memory, settings))
            {
                writer.WriteStartDocument();
                writer.WriteStartElement(
                    "worksheet", SpreadsheetNs);

                writer.WriteStartElement(
                    "sheetData", SpreadsheetNs);

                WriteHeaderRow(writer, 1, new string[]
                {
                "Orden",
                "Competencia ID",
                "Competencia",
                "Promedio gerente",
                "Promedio jefe",
                "Nivel requerido"
                });

                for (int i = 0; i < data.priorities.Count; i++)
                {
                    DevelopmentPriorityExportRow item =
                        data.priorities[i];

                    string r = (i + 2).ToString();

                    writer.WriteStartElement("row", SpreadsheetNs);
                    writer.WriteAttributeString("r", r);

                    WriteNumberCell(writer, "A" + r, item.position);
                    WriteTextCell(writer, "B" + r, item.topicID);
                    WriteTextCell(writer, "C" + r, item.topicTitle);

                    WriteNumberCell(
                        writer, "D" + r, item.managerAverage);

                    WriteNumberCell(
                        writer, "E" + r, item.bossAverage);

                    WriteNumberCell(
                        writer, "F" + r, item.requiredLevel);

                    writer.WriteEndElement();
                }

                writer.WriteEndElement();
                writer.WriteEndElement();
                writer.WriteEndDocument();
            }

            return Encoding.UTF8.GetString(memory.ToArray());
        }
    }

    public static void CreateCompleteExcelFile(
        string filePath,
        ExcelWorkbookData workbook)
    {
        if (workbook == null ||
            workbook.summary == null ||
            workbook.managerRows == null ||
            workbook.bossRows == null ||
            workbook.analysis == null ||
            workbook.developmentPlan == null ||
            workbook.summary.Count != 13 ||
            workbook.managerRows.Count != 65 ||
            workbook.bossRows.Count != 65)
        {
            throw new ArgumentException(
                "El libro Excel tiene datos incompletos."
            );
        }

        string[] sheetNames =
        {
        "Resumen general",
        "Autoevaluación",
        "Evaluación del jefe",
        "Reflexión y análisis",
        "Plan de Desarrollo"
    };

        string[] sheets =
        {
        BuildSummarySheet(workbook.summary),
        BuildAssessmentSheet(workbook.managerRows),
        BuildAssessmentSheet(workbook.bossRows),
        BuildAnalysisSheet(workbook.analysis),
        BuildDevelopmentPlanSheet(workbook.developmentPlan)
    };

        const string officeRelNs =
            "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

        const string packageRelNs =
            "http://schemas.openxmlformats.org/package/2006/relationships";

        StringBuilder contentTypes = new StringBuilder();

        contentTypes.Append(
            "<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
        contentTypes.Append(
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">");
        contentTypes.Append(
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>");
        contentTypes.Append(
            "<Default Extension=\"xml\" ContentType=\"application/xml\"/>");
        contentTypes.Append(
            "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>");

        StringBuilder workbookXml = new StringBuilder();

        workbookXml.Append(
            "<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
        workbookXml.Append(
            "<workbook xmlns=\"" + SpreadsheetNs +
            "\" xmlns:r=\"" + officeRelNs + "\"><sheets>");

        StringBuilder relationships = new StringBuilder();

        relationships.Append(
            "<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
        relationships.Append(
            "<Relationships xmlns=\"" + packageRelNs + "\">");

        for (int i = 0; i < sheetNames.Length; i++)
        {
            int sheetNumber = i + 1;

            contentTypes.Append(
                "<Override PartName=\"/xl/worksheets/sheet" +
                sheetNumber +
                ".xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");

            workbookXml.Append(
                "<sheet name=\"" + sheetNames[i] +
                "\" sheetId=\"" + sheetNumber +
                "\" r:id=\"rId" + sheetNumber + "\"/>");

            relationships.Append(
                "<Relationship Id=\"rId" + sheetNumber +
                "\" Type=\"" + officeRelNs +
                "/worksheet\" Target=\"worksheets/sheet" +
                sheetNumber + ".xml\"/>");
        }

        contentTypes.Append("</Types>");
        workbookXml.Append("</sheets></workbook>");
        relationships.Append("</Relationships>");

        PublishWorkbook(filePath, zip =>
        {
            AddEntry(zip, "[Content_Types].xml",
                contentTypes.ToString());

            AddEntry(zip, "_rels/.rels",
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                "<Relationships xmlns=\"" + packageRelNs + "\">" +
                "<Relationship Id=\"rId1\" Type=\"" +
                officeRelNs +
                "/officeDocument\" Target=\"xl/workbook.xml\"/>" +
                "</Relationships>");

            AddEntry(zip, "xl/workbook.xml",
                workbookXml.ToString());

            AddEntry(zip, "xl/_rels/workbook.xml.rels",
                relationships.ToString());

            for (int i = 0; i < sheets.Length; i++)
            {
                AddEntry(
                    zip,
                    "xl/worksheets/sheet" + (i + 1) + ".xml",
                    sheets[i]
                );
            }
        });
    }

    private static string BuildAnalysisSheet(
        DevelopmentAnalysisExportData data)
    {
        using (MemoryStream memory = new MemoryStream())
        {
            XmlWriterSettings settings = new XmlWriterSettings
            {
                Encoding = new UTF8Encoding(false),
                Indent = true
            };

            using (XmlWriter writer =
                XmlWriter.Create(memory, settings))
            {
                writer.WriteStartDocument();
                writer.WriteStartElement("worksheet", SpreadsheetNs);
                writer.WriteStartElement("sheetData", SpreadsheetNs);

                int row = 1;

                // SECCIÓN 1: REFLEXIONES
                WriteSectionTitle(writer, row++, "REFLEXIONES");

                WriteHeaderRow(writer, row++, new string[]
                {
                "Competencia",
                "Pregunta ID",
                "Etapa",
                "Respuesta"
                });

                foreach (ReflectionExportRow item in data.reflections)
                {
                    WriteTextRow(writer, row++, new string[]
                    {
                    item.topicID,
                    item.questionID,
                    item.stage,
                    item.response
                    });
                }

                row += 2;

                // SECCIÓN 2: INTERPRETACIONES
                WriteSectionTitle(writer, row++, "INTERPRETACIONES");

                WriteHeaderRow(writer, row++, new string[]
                {
                "Competencia",
                "Opciones seleccionadas",
                "Explicación personalizada"
                });

                foreach (InterpretationExportRow item
                         in data.interpretations)
                {
                    string options =
                        item.selectedOptions != null
                        ? string.Join(", ", item.selectedOptions)
                        : "";

                    WriteTextRow(writer, row++, new string[]
                    {
                    item.topicID,
                    options,
                    item.customExplanation
                    });
                }

                row += 2;

                // SECCIÓN 3: COMPORTAMIENTO
                WriteSectionTitle(writer, row++, "COMPORTAMIENTO");

                WriteHeaderRow(writer, row++, new string[]
                {
                "Competencia",
                "Pregunta ID",
                "Tipo",
                "Frecuencia",
                "Opción seleccionada",
                "Respuesta escrita"
                });

                foreach (BehaviorExportRow item in data.behaviors)
                {
                    string r = row.ToString();

                    writer.WriteStartElement("row", SpreadsheetNs);
                    writer.WriteAttributeString("r", r);

                    WriteTextCell(writer, "A" + r, item.topicID);
                    WriteTextCell(writer, "B" + r, item.questionID);
                    WriteTextCell(writer, "C" + r, item.questionType);

                    WriteNumberCell(
                        writer, "D" + r, item.frequencyScore);

                    WriteTextCell(
                        writer, "E" + r, item.selectedOptionID);

                    WriteTextCell(
                        writer, "F" + r, item.writtenResponse);

                    writer.WriteEndElement();
                    row++;
                }

                writer.WriteEndElement();
                writer.WriteEndElement();
                writer.WriteEndDocument();
            }

            return Encoding.UTF8.GetString(memory.ToArray());
        }
    }

    private static void WriteSectionTitle(
        XmlWriter writer, int row, string title)
    {
        WriteTextRow(writer, row, new string[] { title });
    }

    private static void WriteHeaderRow(
        XmlWriter writer, int row, string[] headers)
    {
        WriteTextRow(writer, row, headers);
    }

    private static void WriteTextRow(
        XmlWriter writer, int row, string[] values)
    {
        string r = row.ToString();

        writer.WriteStartElement("row", SpreadsheetNs);
        writer.WriteAttributeString("r", r);

        for (int i = 0; i < values.Length; i++)
        {
            string column = ((char)('A' + i)).ToString();

            WriteTextCell(
                writer,
                column + r,
                values[i]
            );
        }

        writer.WriteEndElement();
    }

}
