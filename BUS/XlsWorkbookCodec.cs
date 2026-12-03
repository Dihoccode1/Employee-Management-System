using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace BUS;

/// <summary>
/// Bộ đọc/ghi tệp Excel .xls không phụ thuộc thư viện ngoài:
/// - Ghi chuẩn nhị phân Excel 97-2003 (OLE2 Compound Document + BIFF8) hỗ trợ tiếng Việt UTF-16LE.
/// - Đọc được cả .xls nhị phân BIFF8, Excel 2003 XML (SpreadsheetML), HTML table .xls và CSV/TSV .xls.
/// </summary>
// Đọc và ghi Excel 97–2003 cho NhapXuatNhanVienExcelBUS.cs, gồm cả các định dạng văn bản được chấp nhận khi nhập.
internal static partial class XlsWorkbookCodec
{
    private const uint _free_sector = 0xFFFFFFFF;
    private const uint _end_of_chain = 0xFFFFFFFE;
    private const uint _fat_sector = 0xFFFFFFFD;
    private const uint _difat_sector = 0xFFFFFFFC;
    private static readonly byte[] _ole2_magic = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];

    // TƯ DUY: Nhận đường dẫn, tên trang_tinh và dữ liệu để ghi một tep XLS.
    public static void WriteXls(string file_path, string sheet_name, IReadOnlyList<IReadOnlyList<object?>> rows)
    {
        // Bước 1: Mã hóa dữ liệu BIFF8 rồi bọc vào bo_chua OLE2.
        byte[] workbook_stream = BuildBiff8Workbook(sheet_name, rows);
        byte[] compound_bytes = WrapInOle2Container(workbook_stream);
        File.WriteAllBytes(file_path, compound_bytes);
    }

    // TƯ DUY: Nhận đường dẫn và trả về các hàng đọc được từ tep.
    public static List<List<string>> ReadXlsRows(string file_path)
    {
        // Bước 1: Xác định định dạng từ dữ liệu đầu tep trước khi chọn cách đọc.
        byte[] raw_bytes = File.ReadAllBytes(file_path);
        if (raw_bytes.Length == 0)
            return [];

        if (raw_bytes.Length >= 8 && raw_bytes.AsSpan(0, 8).SequenceEqual(_ole2_magic))
        {
            byte[] workbook_stream = ExtractWorkbookStreamFromOle2(raw_bytes);
            return ParseBiff8Workbook(workbook_stream);
        }

        string text = DecodeTextWithBom(raw_bytes);
        string trimmed = text.TrimStart();

        if (trimmed.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("<Workbook", StringComparison.OrdinalIgnoreCase))
        {
            return ParseSpreadsheetMlXml(text);
        }

        if (trimmed.Contains("<table", StringComparison.OrdinalIgnoreCase)
            && trimmed.Contains("<tr", StringComparison.OrdinalIgnoreCase))
        {
            return ParseHtmlTable(text);
        }

        return ParseDelimitedText(text);
    }

    // TƯ DUY: Nhận tên trang_tinh và các hàng, trả về phần dữ liệu BIFF8.
    private static byte[] BuildBiff8Workbook(string sheet_name, IReadOnlyList<IReadOnlyList<object?>> rows)
    {
        // Bước 1: Chuẩn bị luồng nhị phân để ghi lần lượt các phần cơ bản.
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.Unicode, leaveOpen: true);

        WriteWorkbookGlobals(writer);

        WriteSheetPointer(writer, stream, sheet_name);

        WriteSheetDimensions(writer, rows);

        WriteSheetCells(writer, rows);

        WriteWindow2(writer);
        WriteRecord(writer, 0x000A, []); // EOF Worksheet

        // Đảm bảo kích thước >= 4096 byte và chia hết cho 512 để không cần MiniStream trong OLE2.
        int min_size = Math.Max(4096, (int)stream.Length);
        int padded_size = ((min_size + 511) / 512) * 512;
        if (padded_size > stream.Length)
            writer.Write(new byte[padded_size - stream.Length]);

        writer.Flush();
        return stream.ToArray();
    }

    // TƯ DUY: Ghi bản ghi mở đầu cho luồng BIFF8.
    private static void WriteBof(BinaryWriter writer, ushort substream_type)
    {
        // Bước 1: Đặt phiên bản và loại luồng trong phần dữ liệu của bản ghi.
        byte[] payload = new byte[16];
        BitConverter.GetBytes((ushort)0x0600).CopyTo(payload, 0); // BIFF8
        BitConverter.GetBytes(substream_type).CopyTo(payload, 2);
        BitConverter.GetBytes((ushort)0x0DBB).CopyTo(payload, 4);
        BitConverter.GetBytes((ushort)0x07CC).CopyTo(payload, 6);
        WriteRecord(writer, 0x0809, payload);
    }

    // TƯ DUY: Ghi thông tin cửa sổ workbook.
    private static void WriteWindow1(BinaryWriter writer)
    {
        // Bước 1: Lưu các thuộc tính cửa sổ mặc định của BIFF8.
        byte[] payload = new byte[18];
        BitConverter.GetBytes((ushort)0).CopyTo(payload, 0);
        BitConverter.GetBytes((ushort)0).CopyTo(payload, 2);
        BitConverter.GetBytes((ushort)15000).CopyTo(payload, 4);
        BitConverter.GetBytes((ushort)9000).CopyTo(payload, 6);
        BitConverter.GetBytes((ushort)0x0038).CopyTo(payload, 8);
        BitConverter.GetBytes((ushort)1).CopyTo(payload, 14);
        BitConverter.GetBytes((ushort)600).CopyTo(payload, 16);
        WriteRecord(writer, 0x003D, payload);
    }

    // TƯ DUY: Ghi thông tin hiển thị của trang_tinh.
    private static void WriteWindow2(BinaryWriter writer)
    {
        // Bước 1: Lưu cờ hiển thị mặc định sau dữ liệu ô.
        byte[] payload = new byte[18];
        BitConverter.GetBytes((ushort)0x06B6).CopyTo(payload, 0);
        BitConverter.GetBytes((ushort)0x0040).CopyTo(payload, 6);
        WriteRecord(writer, 0x023E, payload);
    }

    // TƯ DUY: Ghi các phông mặc định của workbook.
    private static void WriteDefaultFonts(BinaryWriter writer)
    {
        // Font chuẩn (Calibri / Arial 10pt) để các trình đọc Excel ánh xạ đúng XF.
        // Bước 1: Tuân theo thứ tự bảng phông mà các định dạng ô tham chiếu.
        byte[] name_bytes = Encoding.Unicode.GetBytes("Arial");
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);
        bw.Write((ushort)200); // 10pt
        bw.Write((ushort)0);
        bw.Write((ushort)0x7FFF);
        bw.Write((ushort)400); // thuong
        bw.Write((ushort)0);
        bw.Write((byte)0);
        bw.Write((byte)0);
        bw.Write((byte)0);
        bw.Write((byte)0);
        bw.Write((byte)"Arial".Length);
        bw.Write((byte)0x01);
        bw.Write(name_bytes);
        byte[] font_payload = ms.ToArray();
        for (int index = 0; index < 4; index++)
            WriteRecord(writer, 0x0031, font_payload);
    }

    // TƯ DUY: Ghi bảng định dạng ô mặc định.
    private static void WriteDefaultXfs(BinaryWriter writer)
    {
        // Bước 1: Ghi các mục XF để các ô dùng đúng định dạng.
        byte[] style_xf = new byte[20];
        style_xf[4] = 0xF5;
        style_xf[5] = 0xFF;
        style_xf[6] = 0x20;
        style_xf[16] = 0xC0;
        style_xf[17] = 0x20;

        for (int index = 0; index < 15; index++)
            WriteRecord(writer, 0x00E0, style_xf);

        byte[] cell_xf = new byte[20];
        cell_xf[4] = 0x01;
        cell_xf[5] = 0x00;
        cell_xf[6] = 0x20;
        cell_xf[16] = 0xC0;
        cell_xf[17] = 0x20;
        WriteRecord(writer, 0x00E0, cell_xf);
    }

    // TƯ DUY: Ghi kiểu hiển thị mặc định.
    private static void WriteNormalStyle(BinaryWriter writer)
    {
        // Bước 1: Gắn định dạng Normal vào mục quy định.
        byte[] payload = [0x00, 0x80, 0x00, 0xFF];
        WriteRecord(writer, 0x0293, payload);
    }

    // TƯ DUY: Nhận hàng, cột và giá trị số để ghi ô.
    private static void WriteNumberCell(BinaryWriter writer, ushort row, ushort column, double value)
    {
        // Bước 1: Ghi vị trí trước phần số thực.
        using var ms = new MemoryStream(14);
        using var bw = new BinaryWriter(ms);
        bw.Write(row);
        bw.Write(column);
        bw.Write((ushort)15);
        bw.Write(value);
        WriteRecord(writer, 0x0203, ms.ToArray());
    }

    // TƯ DUY: Nhận hàng, cột và văn bản để ghi ô.
    private static void WriteLabelCell(BinaryWriter writer, ushort row, ushort column, string text)
    {
        // Bước 1: Mã hóa nội dung Unicode theo giới hạn ô BIFF8.
        string safe = text.Length > 255 ? text[..255] : text;
        byte[] utf_16 = Encoding.Unicode.GetBytes(safe);
        using var ms = new MemoryStream(9 + utf_16.Length);
        using var bw = new BinaryWriter(ms);
        bw.Write(row);
        bw.Write(column);
        bw.Write((ushort)15);
        bw.Write((ushort)safe.Length);
        bw.Write((byte)0x01); // UTF-16LE
        bw.Write(utf_16);
        WriteRecord(writer, 0x0204, ms.ToArray());
    }

    // TƯ DUY: Nhận mã và dữ liệu, ghi một bản ghi BIFF8.
    private static void WriteRecord(BinaryWriter writer, ushort record_id, byte[] payload)
    {
        // Bước 1: Ghi mã và độ dài trước phần dữ liệu.
        writer.Write(record_id);
        writer.Write((ushort)payload.Length);
        writer.Write(payload);
    }

    // TƯ DUY: Nhận dữ liệu workbook và trả về tep OLE2 hoàn chỉnh.
    private static byte[] WrapInOle2Container(byte[] workbook_stream)
    {
        // Bước 1: Tính số sector và vị trí luong trước khi ghi đầu tep.
        const int sector_size = 512;
        int workbook_sector_count = workbook_stream.Length / sector_size;
        int fat_sector_count = Math.Max(1, (1 + workbook_sector_count + 127) / 128);
        while (fat_sector_count * 128 < 1 + fat_sector_count + workbook_sector_count)
            fat_sector_count++;

        int first_workbook_sector = 1 + fat_sector_count;
        using var result = new MemoryStream();
        using var bw = new BinaryWriter(result);

        WriteOleHeader(bw, sector_size, fat_sector_count);
        WriteOleDirectory(bw, sector_size, first_workbook_sector, workbook_stream.Length);
        WriteOleFat(bw, fat_sector_count, workbook_sector_count, first_workbook_sector);

        // Sectors dau_so_tinh_vung..: Workbook luong
        bw.Write(workbook_stream);
        bw.Flush();
        return result.ToArray();
    }

    // TƯ DUY: Nhận dữ liệu một mục và ghi vào thư mục OLE2.
    private static void WriteDirectoryEntry(byte[] buffer, int offset, string name, byte object_type,
        uint start_sector, uint stream_size, int child_id)
    {
        // Bước 1: Ghi tên, vị trí và độ dài vào các do_lech quy định.
        byte[] name_bytes = Encoding.Unicode.GetBytes(name);
        name_bytes.CopyTo(buffer, offset);
        BitConverter.GetBytes((ushort)(name_bytes.Length + 2)).CopyTo(buffer, offset + 0x40);
        buffer[offset + 0x42] = object_type;
        buffer[offset + 0x43] = 1; // black node
        BitConverter.GetBytes(-1).CopyTo(buffer, offset + 0x44); // trai sibling
        BitConverter.GetBytes(-1).CopyTo(buffer, offset + 0x48); // right sibling
        BitConverter.GetBytes(child_id).CopyTo(buffer, offset + 0x4C);
        BitConverter.GetBytes(start_sector).CopyTo(buffer, offset + 0x74);
        BitConverter.GetBytes(stream_size).CopyTo(buffer, offset + 0x78);
    }

    // TƯ DUY: Nhận tep OLE2, trả về luồng workbook bên trong.
    private static byte[] ExtractWorkbookStreamFromOle2(byte[] data)
    {
        // Bước 1: Đọc kích thước và vị trí các bảng dựa trên phần đầu tep.
        int sector_shift = BitConverter.ToUInt16(data, 0x1E);
        int mini_shift = BitConverter.ToUInt16(data, 0x20);
        int sector_size = 1 << sector_shift;
        int mini_sector_size = 1 << mini_shift;
        uint fat_count = BitConverter.ToUInt32(data, 0x2C);
        uint first_directory_sector = BitConverter.ToUInt32(data, 0x30);
        uint mini_cutoff = BitConverter.ToUInt32(data, 0x38);
        uint first_mini_fat_sector = BitConverter.ToUInt32(data, 0x3C);
        uint first_difat_sector = BitConverter.ToUInt32(data, 0x44);

        List<uint> fat_sector_ids = ReadHeaderFatIds(data, fat_count);
        int entries_per_sector = sector_size / 4;
        ReadAdditionalFatIds(data, sector_size, entries_per_sector, first_difat_sector, fat_count, fat_sector_ids);
        List<uint> fat = ReadFatEntries(data, sector_size, entries_per_sector, fat_sector_ids);
        byte[] directory_bytes = ReadString(data, fat, first_directory_sector, sector_size, int.MaxValue);
        ReadMiniStorage(data, fat, directory_bytes, sector_size, first_mini_fat_sector, out byte[]? mini_stream, out List<uint> minifat);
        return ReadWorkbookEntry(data, directory_bytes, fat, sector_size, mini_stream, minifat, mini_sector_size, mini_cutoff);
    }

    // TƯ DUY: Nhận bảng FAT và vị trí bắt đầu, trả về byte trong chuỗi sector.
    private static byte[] ReadString(byte[] data, List<uint> fat, uint start_sector, int sector_size, int max_bytes)
    {
        // Bước 1: Đi lần lượt theo mục FAT đến hết chuỗi hoặc đủ số byte.
        using var ms = new MemoryStream();
        uint cursor = start_sector;
        int guard = 0;
        while (cursor < fat.Count && cursor != _end_of_chain && cursor != _free_sector && guard++ < 1_000_000)
        {
            int pos = 512 + (int)cursor * sector_size;
            if (pos + sector_size <= data.Length)
                ms.Write(data, pos, sector_size);
            else if (pos < data.Length)
                ms.Write(data, pos, data.Length - pos);

            if (ms.Length >= max_bytes)
                break;
            cursor = fat[(int)cursor];
        }

        byte[] result = ms.ToArray();
        if (max_bytes < result.Length)
            Array.Resize(ref result, max_bytes);
        return result;
    }

    // TƯ DUY: Nhận mini FAT và vị trí đầu, trả về byte trong chuỗi sector nhỏ.
    private static byte[] ReadMiniStream(byte[] mini_stream, List<uint> minifat, uint start_sector, int mini_sector_size, int length)
    {
        // Bước 1: Giới hạn số byte theo độ dài dữ liệu được khai báo.
        using var ms = new MemoryStream(length);
        uint cursor = start_sector;
        int guard = 0;
        while (cursor < minifat.Count && cursor != _end_of_chain && cursor != _free_sector && guard++ < 1_000_000)
        {
            int pos = (int)cursor * mini_sector_size;
            if (pos + mini_sector_size <= mini_stream.Length)
                ms.Write(mini_stream, pos, mini_sector_size);
            else if (pos < mini_stream.Length)
                ms.Write(mini_stream, pos, mini_stream.Length - pos);

            if (ms.Length >= length)
                break;
            cursor = minifat[(int)cursor];
        }

        byte[] result = ms.ToArray();
        if (length < result.Length)
            Array.Resize(ref result, length);
        return result;
    }

    // TƯ DUY: Nhận luồng BIFF8, trả về dữ liệu của trang_tinh đầu.
    private static List<List<string>> ParseBiff8Workbook(byte[] stream)
    {
        // Bước 1: Giải mã các bản ghi theo thứ tự xuất hiện.
        // Bước 2: Đọc bảng định dạng trước, sau đó giải mã các ô thuộc trang_tinh đầu.
        List<(ushort id, byte[] payload)> records = ReadBiffRecords(stream);
        BiffFormats formats = ReadBiffFormats(records);
        SheetCells sheet = ReadFirstSheet(records, formats);
        return BuildSheetRows(sheet);
    }

    // TƯ DUY: Nhận dữ liệu nhị phân, trả về các bản ghi BIFF8 theo thứ tự.
    private static List<(ushort id, byte[] payload)> ReadBiffRecords(byte[] stream)
    {
        // Bước 1: Dùng độ dài của bản ghi để xác định ranh giới kế tiếp.
        var list = new List<(ushort, byte[])>();
        int pos = 0;
        while (pos + 4 <= stream.Length)
        {
            ushort id = BitConverter.ToUInt16(stream, pos);
            ushort length = BitConverter.ToUInt16(stream, pos + 2);
            pos += 4;
            if (id == 0 && length == 0 && pos > 16)
                break;
            int get_value = Math.Min(length, stream.Length - pos);
            byte[] payload = new byte[get_value];
            Buffer.BlockCopy(stream, pos, payload, 0, get_value);
            list.Add((id, payload));
            pos += get_value;
        }
        return list;
    }

    // TƯ DUY: Nhận các bản ghi của bảng chuỗi, trả về danh sách chuỗi BIFF8.
    private static List<string> ParseSstWithContinues(List<(ushort id, byte[] payload)> records, int sst_index)
    {
        // Bước 1: Gom bản ghi đầu và các đoạn CONTINUE ngay sau nó.
        var slices = new List<byte[]> { records[sst_index].payload };
        for (int i = sst_index + 1; i < records.Count && records[i].id == 0x003C; i++)
            slices.Add(records[i].payload);
        if (slices[0].Length < 8)
        {
            return new List<string>();
        }

        // Bước 2: Đọc từng chuỗi theo số mục khai báo và vị trí hiện tại.
        int unique_count = BitConverter.ToInt32(slices[0], 4);
        List<string> result = new List<string>(unique_count);
        SharedStringReader reader = new SharedStringReader(slices);
        for (int string_index = 0; string_index < unique_count && reader.HasNextString(); string_index++)
        {
            result.Add(reader.ReadString());
        }

        return result;
    }

    // Theo dõi vị trí byte qua các đoạn SST và CONTINUE để đọc chuỗi BIFF8.
    private sealed class SharedStringReader
    {
        private readonly List<byte[]> _slices;
        private int _slice_index;
        private int _offset = 8;

        // TƯ DUY: Nhận các đoạn dữ liệu và khởi tạo vị trí đọc chuỗi.
        public SharedStringReader(List<byte[]> slices)
        {
            // Bước 1: Giữ các đoạn và bắt đầu sau tám byte đếm.
            _slices = slices;
        }

        // TƯ DUY: Trả về true nếu còn đủ dữ liệu cho phần đầu chuỗi tiếp theo.
        public bool HasNextString()
        {
            // Bước 1: Ở đoạn cuối, cần đủ ba byte cho số ký tự và cờ.
            return _slice_index < _slices.Count &&
                (_slice_index != _slices.Count - 1 || _offset + 3 <= _slices[_slice_index].Length);
        }

        // TƯ DUY: Đọc chuỗi hiện tại và đưa vị trí đọc sang chuỗi tiếp theo.
        public string ReadString()
        {
            // Bước 1: Đọc số ký tự, cách mã hóa và độ dài thông tin định dạng.
            int character_count = ReadUInt16();
            byte flags = ReadByte();
            bool uses_unicode = (flags & 0x01) != 0;
            int formatting_runs = (flags & 0x08) != 0 ? ReadUInt16() : 0;
            int extension_length = (flags & 0x04) != 0 ? (int)ReadUInt32() : 0;

            // Bước 2: Giữ nội dung chuỗi và bỏ thông tin định dạng đi kèm.
            string text = ReadCharacters(character_count, uses_unicode);
            SkipFormatting(formatting_runs * 4 + extension_length);
            return text;
        }

        // TƯ DUY: Nhận số ký tự và cờ Unicode, trả về nội dung của chuỗi.
        private string ReadCharacters(int character_count, bool uses_unicode)
        {
            // Bước 1: Đọc lần lượt và đổi mã hóa nếu chuyển sang đoạn mới.
            var sb = new StringBuilder(character_count);
            int remaining = character_count;
            while (remaining > 0)
            {
                if (!MoveToCharacterData(ref uses_unicode))
                {
                    break;
                }

                int bytes_per_character = uses_unicode ? 2 : 1;
                int available_characters = (_slices[_slice_index].Length - _offset) / bytes_per_character;
                int characters_to_read = Math.Min(remaining, available_characters);
                if (characters_to_read <= 0)
                    break;

                if (uses_unicode)
                    sb.Append(Encoding.Unicode.GetString(_slices[_slice_index], _offset, characters_to_read * 2));
                else
                    sb.Append(Encoding.Latin1.GetString(_slices[_slice_index], _offset, characters_to_read));

                _offset += characters_to_read * bytes_per_character;
                remaining -= characters_to_read;
            }
            return sb.ToString();
        }

        // TƯ DUY: Cập nhật cờ Unicode khi chuyển đoạn và báo còn dữ liệu để đọc.
        private bool MoveToCharacterData(ref bool uses_unicode)
        {
            // Bước 1: Tiếp tục dùng cờ cũ nếu đoạn hiện tại còn dữ liệu.
            if (_offset < _slices[_slice_index].Length)
            {
                return true;
            }

            // Bước 2: Đọc cờ ở đầu đoạn nối tiếp nếu còn đoạn.
            _slice_index++;
            _offset = 0;
            if (_slice_index >= _slices.Count)
            {
                return false;
            }
            uses_unicode = (ReadByte() & 0x01) != 0;
            return true;
        }

        // TƯ DUY: Nhận số byte định dạng rồi đưa vị trí đọc qua số byte đó.
        private void SkipFormatting(int bytes_to_skip)
        {
            // Bước 1: Bỏ phần còn lại trong từng đoạn rồi chuyển sang đoạn kế tiếp.
            while (bytes_to_skip > 0 && _slice_index < _slices.Count)
            {
                int step = Math.Min(bytes_to_skip, _slices[_slice_index].Length - _offset);
                _offset += step;
                bytes_to_skip -= step;
                if (bytes_to_skip > 0)
                {
                    _slice_index++;
                    _offset = 0;
                }
            }
        }

        // TƯ DUY: Đọc và trả về byte hiện tại, dịch vị trí sang byte kế tiếp.
        private byte ReadByte()
        {
            // Bước 1: Qua đầu đoạn sau khi đã hết byte của đoạn hiện tại.
            while (_offset >= _slices[_slice_index].Length)
            {
                _slice_index++;
                _offset = 0;
            }
            return _slices[_slice_index][_offset++];
        }

        // TƯ DUY: Đọc hai byte và trả về số nguyên 16 bit.
        private ushort ReadUInt16()
        {
            // Bước 1: Ghép byte thấp trước, byte cao sau.
            return (ushort)(ReadByte() | (ReadByte() << 8));
        }
        // TƯ DUY: Đọc bốn byte và trả về số nguyên 32 bit.
        private uint ReadUInt32()
        {
            // Bước 1: Ghép từ byte thấp đến byte cao theo định dạng BIFF8.
            return (uint)(ReadByte() | (ReadByte() << 8) | (ReadByte() << 16) | (ReadByte() << 24));
        }
    }

    // TƯ DUY: Nhận dữ liệu và vị trí, trả về chuỗi Unicode đã đọc.
    private static string ReadBiff8UnicodeString16(byte[] buffer, ref int pos)
    {
        // Bước 1: Đọc số ký tự và cờ trước khi giải mã chữ.
        if (pos + 3 > buffer.Length)
            return string.Empty;

        int character_count = BitConverter.ToUInt16(buffer, pos);
        byte flags = buffer[pos + 2];
        pos += 3;
        bool uses_unicode = (flags & 0x01) != 0;
        if ((flags & 0x08) != 0) pos += 2;
        if ((flags & 0x04) != 0) pos += 4;

        int byte_count = character_count * (uses_unicode ? 2 : 1);
        int safe_bytes = Math.Min(byte_count, Math.Max(0, buffer.Length - pos));
        string text = uses_unicode
            ? Encoding.Unicode.GetString(buffer, pos, safe_bytes)
            : Encoding.Latin1.GetString(buffer, pos, safe_bytes);
        pos += safe_bytes;
        return text;
    }

    // TƯ DUY: Nhận mã RK, trả về giá trị số tương ứng.
    private static double DecodeRk(uint rk)
    {
        // Bước 1: Đọc các bit cờ để chọn số nguyên, số thực và hệ số chia.
        bool scale_100 = (rk & 0x01) != 0;
        bool is_integer = (rk & 0x02) != 0;
        double value = is_integer
            ? ((int)(rk & 0xFFFFFFFC)) >> 2
            : BitConverter.Int64BitsToDouble(((long)(rk & 0xFFFFFFFC)) << 32);
        return scale_100 ? value / 100.0 : value;
    }

    // TƯ DUY: Nhận số, kiểu ô và hệ ngày, trả về chuỗi hiển thị.
    private static string FormatNumericCell(double number, int xf_index, List<int> xf_format_ids,
        Dictionary<int, string> custom_formats, bool is_1904)
    {
        // Bước 1: Kiểm tra định dạng ngày trước khi định dạng như số.
        int fmt_id = xf_index >= 0 && xf_index < xf_format_ids.Count ? xf_format_ids[xf_index] : 0;
        if (IsDateFormat(fmt_id, custom_formats) && number >= 1 && number < 2958466)
        {
            DateTime dt = is_1904
                ? new DateTime(1904, 1, 1).AddDays(number)
                : DateTime.FromOADate(number);
            return dt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        }

        decimal dec = Math.Round((decimal)number, 2);
        return dec.ToString("0.##", CultureInfo.InvariantCulture);
    }

    // TƯ DUY: Nhận mã định dạng và các mẫu tùy chỉnh, trả về true nếu biểu diễn ngày.
    private static bool IsDateFormat(int fmt_id, Dictionary<int, string> custom_formats)
    {
        // Bước 1: Xét mã dựng sẵn rồi xét mẫu do workbook khai báo.
        if (fmt_id is (>= 14 and <= 22) or (>= 45 and <= 47))
            return true;

        if (custom_formats.TryGetValue(fmt_id, out string? format))
            return format.Contains('y', StringComparison.OrdinalIgnoreCase) && format.Contains('d', StringComparison.OrdinalIgnoreCase);

        return false;
    }

    // TƯ DUY: Nhận tọa độ và giá trị ô, cập nhật lưới và giới hạn hàng cột.
    private static void SetCell(Dictionary<(int row, int column), string> cells, int row, int column, string value, ref int max_row, ref int max_col)
    {
        // Bước 1: Lưu giá trị đồng thời cập nhật vị trí xa nhất đã đọc.
        cells[(row, column)] = value;
        if (row > max_row) max_row = row;
        if (column > max_col) max_col = column;
    }

    // TƯ DUY: Nhận XML bảng tính, trả về các hàng ở bảng đầu tiên.
    private static List<List<string>> ParseSpreadsheetMlXml(string xml_text)
    {
        // Bước 1: Tìm phần tử bảng rồi đọc các hàng theo thứ tự.
        var doc = XDocument.Parse(xml_text);
        XNamespace ss = "urn:schemas-microsoft-com:office:spreadsheet";
        XElement? sheet = doc.Root?.Element(ss + "Worksheet") ?? doc.Root?.Elements().FirstOrDefault(e => e.Name.LocalName == "Worksheet");
        XElement? grid = sheet?.Element(ss + "Table") ?? sheet?.Elements().FirstOrDefault(e => e.Name.LocalName == "Table");
        if (grid is null)
            return [];

        var result = new List<List<string>>();
        foreach (XElement row_el in grid.Elements().Where(e => e.Name.LocalName == "Row"))
        {
            List<string> row = ReadSpreadsheetMlRow(row_el);
            result.Add(row);
        }
        return result;
    }

    // TƯ DUY: Nhận hàng XML, trả về các ô theo thứ tự cột.
    private static List<string> ReadSpreadsheetMlRow(XElement row_el)
    {
        // Bước 1: Điền ô trống nếu chỉ số cột bỏ qua một vị trí.
        var row = new List<string>();
        int col_cursor = 1;
        foreach (XElement cell_el in row_el.Elements().Where(e => e.Name.LocalName == "Cell"))
        {
            string? index_attr = cell_el.Attributes().FirstOrDefault(a => a.Name.LocalName == "Index")?.Value;
            if (int.TryParse(index_attr, out int explicit_index) && explicit_index > col_cursor)
            {
                while (col_cursor < explicit_index)
                {
                    row.Add(string.Empty);
                    col_cursor++;
                }
            }
            XElement? data_el = cell_el.Elements().FirstOrDefault(e => e.Name.LocalName == "Data");
            row.Add(data_el?.Value ?? string.Empty);
            col_cursor++;
        }
        return row;
    }

    // TƯ DUY: Nhận HTML và trả về các hàng của bảng.
    private static List<List<string>> ParseHtmlTable(string html_text)
    {
        // Bước 1: Tách hàng, tách ô và giải mã ký tự HTML.
        var result = new List<List<string>>();
        foreach (Match tr in TrRegex().Matches(html_text))
        {
            var row = new List<string>();
            foreach (Match td in TdRegex().Matches(tr.Groups[1].Value))
            {
                string clean = TagRegex().Replace(td.Groups[1].Value, string.Empty);
                row.Add(WebUtility.HtmlDecode(clean).Trim());
            }
            if (row.Count > 0)
                result.Add(row);
        }
        return result;
    }

    // TƯ DUY: Nhận văn bản phân cột, trả về các hàng đã tách.
    private static List<List<string>> ParseDelimitedText(string text)
    {
        // Bước 1: Xác định dấu phân cách rồi đọc từng dòng có nội dung.
        var result = new List<List<string>>();
        using var reader = new StringReader(text);
        char? separator = null;
        string? row;
        while ((row = reader.ReadLine()) is not null)
        {
            if (string.IsNullOrWhiteSpace(row))
                continue;
            separator ??= row.Contains('\t') ? '\t' : ',';
            result.Add(SplitCsvLine(row, separator.Value));
        }
        return result;
    }

    // TƯ DUY: Nhận một dòng và dấu phân cách, trả về danh sách giá trị.
    private static List<string> SplitCsvLine(string row, char separator)
    {
        // Bước 1: Giữ dấu phân cách bên trong cặp ngoặc kép như nội dung ô.
        var fields = new List<string>();
        var current = new StringBuilder();
        bool in_quotes = false;
        for (int i = 0; i < row.Length; i++)
        {
            char ch = row[i];
            if (ch == '"')
            {
                if (in_quotes && i + 1 < row.Length && row[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                    in_quotes = !in_quotes;
            }
            else if (ch == separator && !in_quotes)
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
                current.Append(ch);
        }
        fields.Add(current.ToString());
        return fields;
    }

    // TƯ DUY: Nhận byte văn bản, trả về chuỗi theo kiểu mã hóa nhận diện được.
    private static string DecodeTextWithBom(byte[] bytes)
    {
        // Bước 1: Kiểm tra byte đầu để chọn cách giải mã.
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        return Encoding.UTF8.GetString(bytes);
    }

    // TƯ DUY: Cung cấp biểu thức nhận diện hàng trong HTML.
    [GeneratedRegex(@"<tr[^>]*>(.*?)</tr>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex TrRegex();

    // TƯ DUY: Cung cấp biểu thức nhận diện ô trong HTML.
    [GeneratedRegex(@"<t[hd][^>]*>(.*?)</t[hd]>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex TdRegex();

    // TƯ DUY: Cung cấp biểu thức nhận diện thẻ cần bỏ khỏi nội dung ô.
    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex TagRegex();

    // TƯ DUY: Nhận bộ ghi và tạo các bản ghi cấu hình dùng chung của workbook.
    private static void WriteWorkbookGlobals(BinaryWriter writer)
    {
        // Bước 1: Ghi cấu hình trước để sheet có thể tham chiếu bảng mã, phông và định dạng.
        // 1. Globals Substream
        WriteBof(writer, 0x0005);
        WriteRecord(writer, 0x00E1, BitConverter.GetBytes((ushort)0x04B0)); // INTERFACEHDR
        WriteRecord(writer, 0x00C1, new byte[2]); // MMS
        WriteRecord(writer, 0x00E2, []); // INTERFACEEND
        WriteRecord(writer, 0x0042, BitConverter.GetBytes((ushort)1200)); // CODEPAGE UTF-16LE
        WriteRecord(writer, 0x0161, new byte[2]); // DSF
        WriteWindow1(writer);
        WriteDefaultFonts(writer);
        WriteDefaultXfs(writer);
        WriteNormalStyle(writer);
    }

    // TƯ DUY: Nhận tên trang_tinh và luồng, ghi mục trang_tinh rồi điền lại địa chỉ của nó.
    private static void WriteSheetPointer(BinaryWriter writer, MemoryStream stream, string sheet_name)
    {
        // Bước 1: Giới hạn tên theo BIFF8 trước khi ghi mục vào phần cấu hình.
        string safe_sheet_name = string.IsNullOrWhiteSpace(sheet_name) ? "Employee" : sheet_name.Trim();
        if (safe_sheet_name.Length > 31)
            safe_sheet_name = safe_sheet_name[..31];

        // Giữ vị trí do_lech để điền địa chỉ BOF của trang_tinh sau khi ghi xong Globals.
        byte[] sheet_name_bytes = Encoding.Unicode.GetBytes(safe_sheet_name);
        long sheet_pointer_position = stream.Position + 4;
        using (var sheet_entry_stream = new MemoryStream())
        using (var sheet_entry_writer = new BinaryWriter(sheet_entry_stream))
        {
            sheet_entry_writer.Write((uint)0); // lbPlyPos placeholder
            sheet_entry_writer.Write((ushort)0); // grbit visible trang_tinh
            sheet_entry_writer.Write((byte)safe_sheet_name.Length);
            sheet_entry_writer.Write((byte)0x01); // UTF-16LE
            sheet_entry_writer.Write(sheet_name_bytes);
            WriteRecord(writer, 0x0085, sheet_entry_stream.ToArray()); // BOUNDSHEET
        }

        WriteRecord(writer, 0x000A, []); // EOF Globals

        uint sheet_start_offset = (uint)stream.Position;
        long end_position = stream.Position;
        stream.Position = sheet_pointer_position;
        writer.Write(sheet_start_offset);
        stream.Position = end_position;
    }

    // TƯ DUY: Nhận dữ liệu hàng và ghi kích thước của trang_tinh.
    private static void WriteSheetDimensions(BinaryWriter writer, IReadOnlyList<IReadOnlyList<object?>> rows)
    {
        // Bước 1: Đếm số cột lớn nhất để khai báo vùng chứa dữ liệu.
        // 2. Worksheet Substream
        WriteBof(writer, 0x0010);

        int maximum_column_count = 0;
        foreach (IReadOnlyList<object?> row in rows)
        {
            if (row.Count > maximum_column_count)
                maximum_column_count = row.Count;
        }

        using (var dimensions_stream = new MemoryStream())
        using (var dimensions_writer = new BinaryWriter(dimensions_stream))
        {
            dimensions_writer.Write((uint)0);
            dimensions_writer.Write((uint)rows.Count);
            dimensions_writer.Write((ushort)0);
            dimensions_writer.Write((ushort)maximum_column_count);
            dimensions_writer.Write((ushort)0);
            WriteRecord(writer, 0x0200, dimensions_stream.ToArray()); // DIMENSIONS
        }
    }

    // TƯ DUY: Nhận các hàng và ghi từng ô theo kiểu dữ liệu tương ứng.
    private static void WriteSheetCells(BinaryWriter writer, IReadOnlyList<IReadOnlyList<object?>> rows)
    {
        // Bước 1: Duyệt theo hàng và cột để giữ nguyên vị trí của từng giá trị.
        for (int row_index = 0; row_index < rows.Count; row_index++)
        {
            IReadOnlyList<object?> row = rows[row_index];
            for (int col_index = 0; col_index < row.Count; col_index++)
            {
                object? value = row[col_index];
                if (value is null)
                    continue;

                if (value is decimal dec_value)
                    WriteNumberCell(writer, (ushort)row_index, (ushort)col_index, (double)dec_value);
                else if (value is double dbl_val)
                    WriteNumberCell(writer, (ushort)row_index, (ushort)col_index, dbl_val);
                else if (value is int int_value)
                    WriteNumberCell(writer, (ushort)row_index, (ushort)col_index, int_value);
                else if (value is DateTime dt_val)
                    WriteLabelCell(writer, (ushort)row_index, (ushort)col_index, dt_val.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
                else
                    WriteLabelCell(writer, (ushort)row_index, (ushort)col_index, value.ToString() ?? string.Empty);
            }
        }
    }

    // TƯ DUY: Nhận kích thước sector và số sector FAT để ghi phần đầu OLE2.
    private static void WriteOleHeader(BinaryWriter bw, int sector_size, int fat_sector_count)
    {
        // Bước 1: Điền vị trí các bảng và dấu hiệu định dạng vào đúng do_lech.
        // OLE2 Header (512 cac_byte)
        byte[] title = new byte[sector_size];
        _ole2_magic.CopyTo(title, 0);
        BitConverter.GetBytes((ushort)0x003E).CopyTo(title, 0x18);
        BitConverter.GetBytes((ushort)0x0003).CopyTo(title, 0x1A);
        BitConverter.GetBytes((ushort)0xFFFE).CopyTo(title, 0x1C);
        BitConverter.GetBytes((ushort)9).CopyTo(title, 0x1E);
        BitConverter.GetBytes((ushort)6).CopyTo(title, 0x20);
        BitConverter.GetBytes((uint)fat_sector_count).CopyTo(title, 0x2C);
        BitConverter.GetBytes((uint)0).CopyTo(title, 0x30); // Directory at sector 0
        BitConverter.GetBytes((uint)4096).CopyTo(title, 0x38);
        BitConverter.GetBytes(_end_of_chain).CopyTo(title, 0x3C);
        BitConverter.GetBytes((uint)0).CopyTo(title, 0x40);
        BitConverter.GetBytes(_end_of_chain).CopyTo(title, 0x44);
        BitConverter.GetBytes((uint)0).CopyTo(title, 0x48);

        for (int index = 0; index < 109; index++)
        {
            uint value = index < fat_sector_count ? (uint)(1 + index) : _free_sector;
            BitConverter.GetBytes(value).CopyTo(title, 0x4C + index * 4);
        }
        bw.Write(title);
    }

    // TƯ DUY: Nhận kích thước và vị trí dữ liệu để ghi thư mục OLE2.
    private static void WriteOleDirectory(BinaryWriter bw, int sector_size, int first_workbook_sector, int workbook_length)
    {
        // Bước 1: Ghi mục gốc, mục Workbook và các mục trống theo đúng vị trí.
        // Sector 0: Directory Sector (4 entries x 128 cac_byte)
        byte[] directory_sector = new byte[sector_size];
        WriteDirectoryEntry(directory_sector, 0, "Root Entry", 5, _end_of_chain, 0, child_id: 1);
        WriteDirectoryEntry(directory_sector, 128, "Workbook", 2, (uint)first_workbook_sector, (uint)workbook_length, child_id: -1);
        for (int empty_cell = 2; empty_cell < 4; empty_cell++)
        {
            int offset = empty_cell * 128;
            BitConverter.GetBytes(-1).CopyTo(directory_sector, offset + 0x44);
            BitConverter.GetBytes(-1).CopyTo(directory_sector, offset + 0x48);
            BitConverter.GetBytes(-1).CopyTo(directory_sector, offset + 0x4C);
        }
        bw.Write(directory_sector);
    }

    // TƯ DUY: Nhận thông tin sector để ghi bảng FAT của bo_chua.
    private static void WriteOleFat(BinaryWriter bw, int fat_sector_count, int workbook_sector_count, int first_workbook_sector)
    {
        // Bước 1: Đánh dấu các sector hệ thống và nối các sector của workbook theo thứ tự.
        // Sectors 1..fat_vung_so_luong: FAT
        int total_fat_slots = fat_sector_count * 128;
        uint[] fat = new uint[total_fat_slots];
        Array.Fill(fat, _free_sector);
        fat[0] = _end_of_chain;
        for (int index = 0; index < fat_sector_count; index++)
            fat[1 + index] = _fat_sector;
        for (int index = 0; index < workbook_sector_count; index++)
            fat[first_workbook_sector + index] = index == workbook_sector_count - 1 ? _end_of_chain : (uint)(first_workbook_sector + index + 1);

        foreach (uint item in fat)
            bw.Write(item);
    }

    // TƯ DUY: Nhận phần đầu OLE2, trả về các sector FAT khai báo trực tiếp.
    private static List<uint> ReadHeaderFatIds(byte[] data, uint fat_count)
    {
        // Bước 1: Bỏ các mục trống và dừng khi đủ số sector khai báo.
        var fat_sector_ids = new List<uint>();
        for (int index = 0; index < 109 && fat_sector_ids.Count < fat_count; index++)
        {
            uint sector_id = BitConverter.ToUInt32(data, 0x4C + index * 4);
            if (sector_id != _free_sector)
                fat_sector_ids.Add(sector_id);
        }
        return fat_sector_ids;
    }

    // TƯ DUY: Nhận thông tin DIFAT và bổ sung các sector FAT vượt sức chứa phần đầu.
    private static void ReadAdditionalFatIds(byte[] data, int sector_size, int entries_per_sector,
        uint first_difat_sector, uint fat_count, List<uint> fat_sector_ids)
    {
        // Bước 1: Mỗi sector DIFAT chỉ tới sector tiếp theo ở mục cuối.
        uint difat_sector = first_difat_sector;
        while (difat_sector != _end_of_chain && difat_sector != _free_sector && fat_sector_ids.Count < fat_count)
        {
            int pos = 512 + (int)difat_sector * sector_size;
            if (pos + sector_size > data.Length)
                break;

            for (int index = 0; index < entries_per_sector - 1 && fat_sector_ids.Count < fat_count; index++)
            {
                uint sector_id = BitConverter.ToUInt32(data, pos + index * 4);
                if (sector_id != _free_sector)
                    fat_sector_ids.Add(sector_id);
            }
            difat_sector = BitConverter.ToUInt32(data, pos + (entries_per_sector - 1) * 4);
        }
    }

    // TƯ DUY: Nhận các sector FAT, trả về bảng liên kết để đọc chuỗi sector.
    private static List<uint> ReadFatEntries(byte[] data, int sector_size, int entries_per_sector, List<uint> fat_sector_ids)
    {
        // Bước 1: Bỏ sector nằm ngoài tep và đọc các mục hợp lệ theo đúng thứ tự.
        var fat = new List<uint>(fat_sector_ids.Count * entries_per_sector);
        foreach (uint sector_id in fat_sector_ids)
        {
            int pos = 512 + (int)sector_id * sector_size;
            if (pos + sector_size > data.Length)
                continue;
            for (int index = 0; index < entries_per_sector; index++)
                fat.Add(BitConverter.ToUInt32(data, pos + index * 4));
        }
        return fat;
    }

    // TƯ DUY: Nhận thư mục và bảng FAT, trả về dữ liệu mini luong nếu có.
    private static void ReadMiniStorage(byte[] data, List<uint> fat, byte[] directory_bytes, int sector_size,
        uint first_mini_fat_sector, out byte[]? mini_stream, out List<uint> minifat)
    {
        // Bước 1: Đọc mini FAT rồi dùng mục gốc để xác định vị trí dữ liệu nhỏ.
        mini_stream = null;
        minifat = new List<uint>();
        if (first_mini_fat_sector != _end_of_chain && first_mini_fat_sector != _free_sector)
        {
            byte[] mini_fat_bytes = ReadString(data, fat, first_mini_fat_sector, sector_size, int.MaxValue);
            for (int pos = 0; pos + 4 <= mini_fat_bytes.Length; pos += 4)
                minifat.Add(BitConverter.ToUInt32(mini_fat_bytes, pos));
        }

        uint root_start = BitConverter.ToUInt32(directory_bytes, 0x74);
        int origin_size = (int)Math.Min(int.MaxValue, BitConverter.ToUInt32(directory_bytes, 0x78));
        if (root_start != _end_of_chain && root_start != _free_sector && origin_size > 0)
            mini_stream = ReadString(data, fat, root_start, sector_size, origin_size);
    }

    // TƯ DUY: Nhận thư mục và dữ liệu OLE2, trả về luồng Workbook hoặc báo lỗi.
    private static byte[] ReadWorkbookEntry(byte[] data, byte[] directory_bytes, List<uint> fat, int sector_size,
        byte[]? mini_stream, List<uint> minifat, int mini_sector_size, uint mini_cutoff)
    {
        // Bước 1: Tìm mục Workbook hoặc Book và chọn cách đọc phù hợp với kích thước.
        for (int entry_offset = 0; entry_offset + 128 <= directory_bytes.Length; entry_offset += 128)
        {
            ushort name_len = BitConverter.ToUInt16(directory_bytes, entry_offset + 0x40);
            byte type = directory_bytes[entry_offset + 0x42];
            if (type != 2 || name_len < 2 || name_len > 64)
                continue;

            string entry_name = Encoding.Unicode.GetString(directory_bytes, entry_offset, name_len - 2);
            if (!entry_name.Equals("Workbook", StringComparison.OrdinalIgnoreCase)
                && !entry_name.Equals("Book", StringComparison.OrdinalIgnoreCase))
                continue;

            uint start = BitConverter.ToUInt32(directory_bytes, entry_offset + 0x74);
            long size = BitConverter.ToUInt32(directory_bytes, entry_offset + 0x78);
            if (size < mini_cutoff && mini_stream is not null && minifat.Count > 0)
                return ReadMiniStream(mini_stream, minifat, start, mini_sector_size, (int)size);

            return ReadString(data, fat, start, sector_size, (int)size);
        }

        throw new InvalidDataException("Tệp .xls không chứa luồng dữ liệu Workbook hợp lệ.");
    }

    // TƯ DUY: Nhận các bản ghi và trả về bảng chuỗi, định dạng ô và hệ ngày của workbook.
    private static BiffFormats ReadBiffFormats(List<(ushort id, byte[] payload)> records)
    {
        // Bước 1: Đọc các bản ghi toàn cục trước khi diễn giải giá trị từng ô.
        BiffFormats formats = new BiffFormats();
        for (int index = 0; index < records.Count; index++)
        {
            (ushort id, byte[] payload) = records[index];
            if (id == 0x0022 && payload.Length >= 2)
                formats.Uses1904Dates = BitConverter.ToUInt16(payload, 0) != 0;
            else if (id == 0x041E && payload.Length >= 5)
            {
                int fmt_id = BitConverter.ToUInt16(payload, 0);
                int pos = 2;
                formats.CustomFormats[fmt_id] = ReadBiff8UnicodeString16(payload, ref pos);
            }
            else if (id == 0x00E0 && payload.Length >= 4)
                formats.CellFormats.Add(BitConverter.ToUInt16(payload, 2));
            else if (id == 0x00FC)
                formats.SharedStrings = ParseSstWithContinues(records, index);
        }
        return formats;
    }

    // TƯ DUY: Nhận bản ghi và định dạng, trả về lưới ô của trang_tinh đầu tiên.
    private static SheetCells ReadFirstSheet(List<(ushort id, byte[] payload)> records, BiffFormats formats)
    {
        // Bước 1: Chỉ chuyển bản ghi dữ liệu của sheet đầu cho bộ đọc ô.
        SheetCells sheet = new SheetCells();
        foreach ((ushort id, byte[] payload) in records)
        {
            if (IsInFirstSheet(sheet, id, payload))
            {
                ReadCellRecord(sheet, formats, id, payload);
            }
        }
        return sheet;
    }

    // TƯ DUY: Nhận bản ghi và trạng thái trang_tinh, trả về true nếu bản ghi nằm trong trang_tinh đầu.
    private static bool IsInFirstSheet(SheetCells sheet, ushort id, byte[] payload)
    {
        // Bước 1: Theo dõi độ sâu của cặp bản ghi mở và đóng trước khi đọc ô.
        if (id == 0x0809)
        {
            ushort dt = payload.Length >= 4 ? BitConverter.ToUInt16(payload, 2) : (ushort)0;
            sheet.Depth++;
            if (!sheet.Finished && sheet.Depth == 1 && dt == 0x0010)
                sheet.InFirstSheet = true;
            return false;
        }
        if (id == 0x000A)
        {
            if (sheet.InFirstSheet && sheet.Depth == 1)
            {
                sheet.InFirstSheet = false;
                sheet.Finished = true;
            }
            if (sheet.Depth > 0)
                sheet.Depth--;
            return false;
        }

        return sheet.InFirstSheet;
    }

    // TƯ DUY: Nhận một bản ghi ô và cập nhật lưới kết quả của trang_tinh.
    private static void ReadSharedStringCell(SheetCells sheet, BiffFormats formats, byte[] payload)
    {
        // Bước 1: Đọc vị trí ô rồi lấy nội dung qua chỉ số trong bảng chuỗi.
        int r = BitConverter.ToUInt16(payload, 0);
        int c = BitConverter.ToUInt16(payload, 2);
        int sst_index = BitConverter.ToInt32(payload, 6);
        SetCell(sheet.Values, r, c, sst_index >= 0 && sst_index < formats.SharedStrings.Count ? formats.SharedStrings[sst_index] : string.Empty, ref sheet.MaximumRow, ref sheet.MaximumColumn);
    }

    // TƯ DUY: Nhận một bản ghi ô và cập nhật lưới kết quả của trang_tinh.
    private static void ReadTextCell(SheetCells sheet, byte[] payload)
    {
        // Bước 1: Đọc chuỗi Unicode có sẵn trong bản ghi nhãn.
        int r = BitConverter.ToUInt16(payload, 0);
        int c = BitConverter.ToUInt16(payload, 2);
        int pos = 6;
        string value = ReadBiff8UnicodeString16(payload, ref pos);
        SetCell(sheet.Values, r, c, value, ref sheet.MaximumRow, ref sheet.MaximumColumn);
    }

    // TƯ DUY: Nhận một bản ghi ô và cập nhật lưới kết quả của trang_tinh.
    private static void ReadNumberCell(SheetCells sheet, BiffFormats formats, byte[] payload)
    {
        // Bước 1: Đọc số thực và hiển thị theo định dạng gốc.
        int r = BitConverter.ToUInt16(payload, 0);
        int c = BitConverter.ToUInt16(payload, 2);
        int xf = BitConverter.ToUInt16(payload, 4);
        double number = BitConverter.ToDouble(payload, 6);
        SetCell(sheet.Values, r, c, FormatNumericCell(number, xf, formats.CellFormats, formats.CustomFormats, formats.Uses1904Dates), ref sheet.MaximumRow, ref sheet.MaximumColumn);
    }

    // TƯ DUY: Nhận một bản ghi ô và cập nhật lưới kết quả của trang_tinh.
    private static void ReadPackedNumberCell(SheetCells sheet, BiffFormats formats, byte[] payload)
    {
        // Bước 1: Giải mã số nén RK trước khi áp dụng định dạng.
        int r = BitConverter.ToUInt16(payload, 0);
        int c = BitConverter.ToUInt16(payload, 2);
        int xf = BitConverter.ToUInt16(payload, 4);
        double number = DecodeRk(BitConverter.ToUInt32(payload, 6));
        SetCell(sheet.Values, r, c, FormatNumericCell(number, xf, formats.CellFormats, formats.CustomFormats, formats.Uses1904Dates), ref sheet.MaximumRow, ref sheet.MaximumColumn);
    }

    // TƯ DUY: Nhận một bản ghi ô và cập nhật lưới kết quả của trang_tinh.
    private static void ReadPackedNumberGroup(SheetCells sheet, BiffFormats formats, byte[] payload)
    {
        // Bước 1: Mỗi mục số trong nhóm tương ứng với một cột kế tiếp.
        int r = BitConverter.ToUInt16(payload, 0);
        int col_first = BitConverter.ToUInt16(payload, 2);
        int rk_count = (payload.Length - 6) / 6;
        for (int i = 0; i < rk_count; i++)
        {
            int offset = 4 + i * 6;
            int xf = BitConverter.ToUInt16(payload, offset);
            double number = DecodeRk(BitConverter.ToUInt32(payload, offset + 2));
            SetCell(sheet.Values, r, col_first + i, FormatNumericCell(number, xf, formats.CellFormats, formats.CustomFormats, formats.Uses1904Dates), ref sheet.MaximumRow, ref sheet.MaximumColumn);
        }
    }

    // TƯ DUY: Nhận một bản ghi ô và cập nhật lưới kết quả của trang_tinh.
    private static void ReadFormulaCell(SheetCells sheet, BiffFormats formats, byte[] payload)
    {
        // Bước 1: Ghi số trực tiếp hoặc nhớ vị trí ô để nhận chuỗi kế tiếp.
        int r = BitConverter.ToUInt16(payload, 0);
        int c = BitConverter.ToUInt16(payload, 2);
        int xf = BitConverter.ToUInt16(payload, 4);
        if (payload[12] == 0xFF && payload[13] == 0xFF)
            sheet.PendingFormulaCell = payload[6] == 0 ? (r, c) : (-1, -1);
        else
        {
            double number = BitConverter.ToDouble(payload, 6);
            SetCell(sheet.Values, r, c, FormatNumericCell(number, xf, formats.CellFormats, formats.CustomFormats, formats.Uses1904Dates), ref sheet.MaximumRow, ref sheet.MaximumColumn);
        }
    }

    // TƯ DUY: Nhận một bản ghi ô và cập nhật lưới kết quả của trang_tinh.
    private static void ReadFormulaText(SheetCells sheet, byte[] payload)
    {
        // Bước 1: Gắn chuỗi kết quả vào ô công thức đang chờ.
        int pos = 0;
        string value = ReadBiff8UnicodeString16(payload, ref pos);
        SetCell(sheet.Values, sheet.PendingFormulaCell.row, sheet.PendingFormulaCell.column, value, ref sheet.MaximumRow, ref sheet.MaximumColumn);
        sheet.PendingFormulaCell = (-1, -1);
    }

    // TƯ DUY: Nhận mã bản ghi và dữ liệu, chọn hàm đọc đúng loại ô.
    private static void ReadCellRecord(SheetCells sheet, BiffFormats formats, ushort id, byte[] payload)
    {
        // Bước 1: Kiểm tra độ dài tối thiểu trước khi đọc do_lech của từng kiểu ô.
        if (id == 0x00FD && payload.Length >= 10)
        {
            ReadSharedStringCell(sheet, formats, payload);
        }
        else if (id == 0x0204 && payload.Length >= 9)
        {
            ReadTextCell(sheet, payload);
        }
        else if (id == 0x0203 && payload.Length >= 14)
        {
            ReadNumberCell(sheet, formats, payload);
        }
        else if (id == 0x027E && payload.Length >= 10)
        {
            ReadPackedNumberCell(sheet, formats, payload);
        }
        else if (id == 0x00BD && payload.Length >= 12)
        {
            ReadPackedNumberGroup(sheet, formats, payload);
        }
        else
        {
            ReadFormulaRecord(sheet, formats, id, payload);
        }
    }

    // TƯ DUY: Nhận mã và dữ liệu bản ghi công thức, cập nhật giá trị trong lưới ô.
    private static void ReadFormulaRecord(SheetCells sheet, BiffFormats formats, ushort id, byte[] payload)
    {
        // Bước 1: Chọn đọc công thức hoặc chuỗi kết quả nối tiếp.
        if (id == 0x0006 && payload.Length >= 14)
        {
            ReadFormulaCell(sheet, formats, payload);
        }
        else if (id == 0x0207 && sheet.PendingFormulaCell.row >= 0)
        {
            ReadFormulaText(sheet, payload);
        }
    }

    // TƯ DUY: Nhận lưới ô và trả về dữ liệu theo thứ tự từng hàng.
    private static List<List<string>> BuildSheetRows(SheetCells sheet)
    {
        // Bước 1: Điền chuỗi rỗng vào ô không có dữ liệu để giữ đúng vị trí cột.
        if (sheet.MaximumRow < 0)
            return [];

        var rows = new List<List<string>>(sheet.MaximumRow + 1);
        for (int r = 0; r <= sheet.MaximumRow; r++)
        {
            var row = new List<string>(sheet.MaximumColumn + 1);
            for (int c = 0; c <= sheet.MaximumColumn; c++)
                row.Add(sheet.Values.TryGetValue((r, c), out string? value) ? value : string.Empty);
            rows.Add(row);
        }
        return rows;
    }

    // Giữ các bảng định dạng BIFF8 để những hàm đọc ô dùng chung.
    private sealed class BiffFormats
    {
        public List<string> SharedStrings { get; set; } = new List<string>();
        public Dictionary<int, string> CustomFormats { get; } = new Dictionary<int, string>();
        public List<int> CellFormats { get; } = new List<int>();
        public bool Uses1904Dates { get; set; }
    }

    // Giữ các ô đã đọc và vị trí hiện tại khi theo dõi trang_tinh trong workbook.
    private sealed class SheetCells
    {
        public Dictionary<(int row, int column), string> Values = new Dictionary<(int row, int column), string>();
        public int MaximumRow = -1;
        public int MaximumColumn = -1;
        public int Depth;
        public bool InFirstSheet;
        public bool Finished;
        public (int row, int column) PendingFormulaCell = (-1, -1);
    }
}
