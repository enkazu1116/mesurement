using System.Text.Json;
using System.Text.Json.Serialization;

namespace MeasurementSystem.Domain.Shared;

/// <summary>
/// 機密値を JSON に書き出す／JSON から読み込むことを禁止するコンバーター。
/// </summary>
/// <remarks>
/// ログ出力やレスポンスへの混入を防ぐため、型に
/// <c>[JsonConverter(typeof(NotSerializableJsonConverter&lt;T&gt;))]</c> を付けて使う。
/// 受け取り側の DTO は string で受け、境界で機密値の型に変換すること。
/// </remarks>
public sealed class NotSerializableJsonConverter<T> : JsonConverter<T>
{
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        throw new NotSupportedException($"{typeof(T).Name} は JSON から直接読み込めません。DTO で文字列として受け取り、境界で変換してください。");

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
        throw new NotSupportedException($"{typeof(T).Name} は機密値のため JSON に書き出せません。");
}
