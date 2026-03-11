namespace WhereIsBackyardBuilder;

public static class Constants
{
    public const double TargetLatitude = 37.551447;
    public const double TargetLongitude = 127.047016;

    public const double LogoSize = 200;
    public const double ArrowToLogoRatio = 1.7;

    public static readonly string LocationUnavailable =
        "위치를 사용할 수 없음\n" +
        "位置情報を利用できません\n" +
        "Location unavailable\n" +
        "Localisation indisponible";

    public static readonly string LocationPermissionDenied =
        "위치 권한이 거부되었습니다\n" +
        "位置情報へのアクセスが拒否されました\n" +
        "Location permission denied\n" +
        "Permission de localisation refusée";

    public static readonly string ComputingDistance =
        "計算中...\n" +
        "계산 중...\n" +
        "Calculating...\n" +
        "Calcul en cours...";
}
