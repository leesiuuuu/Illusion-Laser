using System.Collections.Generic;
using UnityEngine;

// 문자열 3맵(Floor/Entity/Color)을 셀 좌표 기준 데이터로 파싱한다.
public class LevelParser
{
    public ParsedLevel Parse(LevelData data)
    {
        ParsedLevel level = new ParsedLevel();

        string[] floorRows = SplitRows(data.FloorMap);
        string[] entityRows = SplitRows(data.EntityMap);
        string[] colorRows = SplitRows(data.ColorMap);

        int rowCount = floorRows.Length;

        for (int row = 0; row < rowCount; row++)
        {
            string floorLine = floorRows[row];

            for (int col = 0; col < floorLine.Length; col++)
            {
                // 첫 줄이 위쪽(z 큰 쪽)이 되도록 y를 뒤집는다.
                Vector2Int cell = new Vector2Int(col, rowCount - 1 - row);

                char colorChar = CharAt(colorRows, row, col);
                ParseFloor(level, cell, floorLine[col], colorChar);
                ParseEntity(level, cell, CharAt(entityRows, row, col), colorChar);
            }
        }

        return level;
    }

    private void ParseFloor(ParsedLevel level, Vector2Int cell, char c, char colorChar)
    {
        switch (c)
        {
            case '#': level.Grounds[cell] = GroundType.All; break;
            case 'R':
                level.Grounds[cell] = GroundType.OnlyBlock;
                // ColorMap에 색이 지정돼 있으면 '그 색만 놓을 수 있는' 색 게이트로 등록
                if (IsColorChar(colorChar))
                    level.ColorGates[cell] = ParseColor(colorChar);
                break;
            // 공백 등 그 외 = 바닥 없음
        }
    }

    // ColorMap 칸이 실제 색 문자인지 (공백=색 없음과 구분)
    private bool IsColorChar(char c) => c is 'R' or 'B' or 'Y' or 'G' or 'P' or 'O' or 'C' or 'U' or 'W';

    private void ParseEntity(ParsedLevel level, Vector2Int cell, char entity, char color)
    {
        switch (entity)
        {
            case 'S': level.StartCell = cell; break;
            case 'G': level.Goals.Add(cell); break;
            case 'C': level.Converters.Add(cell); break;
            case 'B': level.Boxes.Add(new ParsedBox(cell, EntityType.Normal, ParseColor(color))); break;
            case 's': level.Boxes.Add(new ParsedBox(cell, EntityType.Stack, ParseColor(color))); break;
            case 'q': level.Boxes.Add(new ParsedBox(cell, EntityType.Queue, ParseColor(color))); break;
            // 공백 등 그 외 = 없음
        }
    }

    private ElementColor ParseColor(char c)
    {
        return c switch
        {
            'R' => ElementColor.Red,
            'B' => ElementColor.Blue,
            'Y' => ElementColor.Yellow,
            'G' => ElementColor.Green,
            'P' => ElementColor.Pink,
            'O' => ElementColor.Orange,
            'C' => ElementColor.Cyan,
            'U' => ElementColor.Purple,
            'W' => ElementColor.White,
            _ => ElementColor.Red,   // 색 미지정 시 기본값
        };
    }

    // 줄 단위로 나누고 캐리지 리턴(\r) 제거
    private string[] SplitRows(string map)
    {
        if (string.IsNullOrEmpty(map))
            return new string[0];

        return map.Replace("\r", "").Split('\n');
    }

    // 행/열이 맵 범위를 벗어나면 공백 취급 (맵마다 길이가 달라도 안전)
    private char CharAt(string[] rows, int row, int col)
    {
        if (row < 0 || row >= rows.Length) return ' ';
        if (col < 0 || col >= rows[row].Length) return ' ';
        return rows[row][col];
    }
}

// 파싱 결과. LevelLoader가 이걸 받아 실제 오브젝트를 생성·등록한다.
public class ParsedLevel
{
    public Dictionary<Vector2Int, GroundType> Grounds = new();
    public List<ParsedBox> Boxes = new();
    public Vector2Int StartCell;
    public List<Vector2Int> Goals = new();
    public List<Vector2Int> Converters = new();
    public Dictionary<Vector2Int, ElementColor> ColorGates = new();   // 색을 요구하는 칸
}

public struct ParsedBox
{
    public Vector2Int Cell;
    public EntityType Tag;
    public ElementColor Color;

    public ParsedBox(Vector2Int cell, EntityType tag, ElementColor color)
    {
        Cell = cell;
        Tag = tag;
        Color = color;
    }
}
