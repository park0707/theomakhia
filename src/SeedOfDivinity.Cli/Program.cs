using SeedOfDivinity.Core.Deterministic;
using SeedOfDivinity.Core.Divinity;
using SeedOfDivinity.Core.Map;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine("=== Theomakhía (테오마키아) 헤드리스 시뮬레이션 검증 CLI ===");

var rng = new DeterministicRng(20261125UL);
var grid = new TileGrid(12, 12);
grid.GenerateProceduralTerrain(rng);

var playerDivinity = new DivinityPool(initialMaxDivinity: 1000, crisisThresholdPercent: 20);
Console.WriteLine($"[초기화 완료] 맵 크기: {grid.Width}x{grid.Height} 사각형 그리드 | 신성 레벨: {playerDivinity.DivinityLevel} | 신성력: {playerDivinity.CurrentDivinity}/{playerDivinity.MaxDivinity}");

playerDivinity.TrySpendForMiracle(cost: 300, isSavingFollowers: true);
int gained = playerDivinity.ProcessTurnGeneration(followerCount: 500, baseFaithRatePer100: 15);
Console.WriteLine($"[1턴 종료] 기적 행사(-300) 후 턴 회복(+{gained}) -> 현재 신성력: {playerDivinity.CurrentDivinity}/{playerDivinity.MaxDivinity} (희생 구원 누적: {playerDivinity.CumulativeSacrificeSaves}회)");
