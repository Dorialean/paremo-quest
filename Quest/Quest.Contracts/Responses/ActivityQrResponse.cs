namespace Quest.Contracts.Responses;

/// <summary>Активность с QR-токеном для рендера QR-изображения во view (Фаза E).</summary>
public sealed record ActivityQrResponse(
    int ActivityId,
    int ZoneId,
    string ActivityName,
    int Points,
    string QrToken,
    bool QrEnabled,
    DateTime? ExpiresAt);