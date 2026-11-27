namespace SeedOfDivinity.Core.Map;

/// <summary>
/// 2.5D 아이소메트릭 사각형 타일 그리드의 정수 좌표(X, Y)를 나타냅니다.
/// </summary>
/// <param name="X">가로(열) 격자 좌표</param>
/// <param name="Y">세로(행) 격자 좌표</param>
public readonly record struct TileCoord(int X, int Y)
{
    /// <summary>
    /// 두 사각형 타일 사이의 맨해튼 거리(|dX| + |dY|)를 계산합니다.
    /// </summary>
    public int ManhattanDistanceTo(TileCoord other)
        => Math.Abs(X - other.X) + Math.Abs(Y - other.Y);
}

/// <summary>
/// 타일의 기본 지형 종류를 정의합니다.
/// </summary>
public enum TerrainType
{
    /// <summary>깊은 바다 (기본 이동 불가)</summary>
    DeepWater = 0,
    /// <summary>평원 (도시 건설 및 농경 적합)</summary>
    Plains = 1,
    /// <summary>숲 (목재 및 자연공학 보너스)</summary>
    Forest = 2,
    /// <summary>언덕/광산 지대 (광물 및 기계공학 보너스)</summary>
    Hills = 3,
    /// <summary>성지 지형 (성소 건설 시 신앙심 보너스)</summary>
    SacredGround = 4
}

/// <summary>
/// 개별 사각형 타일의 상태 데이터를 담는 클래스입니다.
/// </summary>
public sealed class TileData
{
    /// <summary>타일 격자 좌표</summary>
    public TileCoord Coord { get; }

    /// <summary>타일 지형 종류</summary>
    public TerrainType Terrain { get; set; }

    /// <summary>이 타일을 영토로 소유한 신(문명)의 ID (소유자가 없으면 null)</summary>
    public int? OwnerGodId { get; set; }

    /// <summary>타일 데이터를 초기화합니다.</summary>
    public TileData(TileCoord coord, TerrainType terrain)
    {
        Coord = coord;
        Terrain = terrain;
    }
}

/// <summary>
/// 사각형 타일 그리드 기반 월드맵을 관리하고 절차적(랜덤) 지형을 생성하는 클래스입니다.
/// </summary>
public sealed class TileGrid
{
    private readonly TileData[,] _tiles;

    /// <summary>월드맵 가로 타일 칸수</summary>
    public int Width { get; }

    /// <summary>월드맵 세로 타일 칸수</summary>
    public int Height { get; }

    /// <summary>
    /// 지정된 크기의 사각형 타일 그리드를 생성합니다.
    /// </summary>
    public TileGrid(int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "타일 그리드 크기는 1 이상이어야 합니다.");
        }

        Width = width;
        Height = height;
        _tiles = new TileData[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                _tiles[x, y] = new TileData(new TileCoord(x, y), TerrainType.Plains);
            }
        }
    }

    /// <summary>
    /// 좌표가 월드맵 범위 내에 있는지 확인합니다.
    /// </summary>
    public bool IsInBounds(TileCoord coord)
        => coord.X >= 0 && coord.X < Width && coord.Y >= 0 && coord.Y < Height;

    /// <summary>
    /// 지정된 좌표의 타일 데이터를 가져옵니다.
    /// </summary>
    public TileData GetTile(TileCoord coord)
    {
        if (!IsInBounds(coord))
        {
            throw new ArgumentOutOfRangeException(nameof(coord), $"범위를 벗어난 타일 좌표입니다: ({coord.X}, {coord.Y})");
        }
        return _tiles[coord.X, coord.Y];
    }

    /// <summary>
    /// 시드 기반 결정론적 난수기를 사용하여 매 판 새로운 지형 분포를 절차적으로 생성합니다.
    /// </summary>
    public void GenerateProceduralTerrain(Deterministic.DeterministicRng rng)
    {
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                int roll = rng.NextInt(0, 100);
                TerrainType terrain = roll switch
                {
                    < 12 => TerrainType.DeepWater,
                    < 55 => TerrainType.Plains,
                    < 78 => TerrainType.Forest,
                    < 94 => TerrainType.Hills,
                    _ => TerrainType.SacredGround
                };
                _tiles[x, y].Terrain = terrain;
            }
        }
    }
}
