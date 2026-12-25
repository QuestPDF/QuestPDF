using System;
using System.Diagnostics.CodeAnalysis;
using QuestPDF.Helpers;

namespace QuestPDF.Infrastructure;

/// <summary>
/// Represents a color with four components: alpha (opacity), red, green and blue. Each component is a number from 0 to 255.
/// </summary>
/// <remarks>
/// <para>In hex notation, the alpha component comes first: <c>#AARRGGBB</c>. This order is different from CSS, where the alpha component comes last (<c>#RRGGBBAA</c>).</para>
/// <para>A text or a number in hex notation can be used wherever a color is expected, for example <c>container.Background("#FF8800")</c> or <c>container.Background(0xFF8800)</c>.</para>
/// </remarks>
public readonly struct Color
{
    /// <summary>
    /// The color as a single number in the ARGB format: <c>0xAARRGGBB</c>.
    /// </summary>
    public uint Hex { get; }
    
    /// <summary>
    /// The alpha (opacity) component, from 0 (fully transparent) to 255 (fully opaque).
    /// </summary>
    public byte Alpha => (byte) ((Hex & 0xFF000000) >> 24);
    
    /// <summary>
    /// The red component, from 0 to 255.
    /// </summary>
    public byte Red => (byte) ((Hex & 0xFF0000) >> 16);
    
    /// <summary>
    /// The green component, from 0 to 255.
    /// </summary>
    public byte Green => (byte) ((Hex & 0x00FF00) >> 8);
    
    /// <summary>
    /// The blue component, from 0 to 255.
    /// </summary>
    public byte Blue => (byte) (Hex & 0x0000FF);

    /// <summary>
    /// Creates a new color from a hex value following the ARGB format.
    /// For example 0xFF0000FF represents a fully opaque blue color.
    /// </summary>
    public Color(uint hex)
    {
        Hex = hex;
    }


    /// <summary>
    /// Creates a new color instance with the specified alpha transparency value.
    /// The alpha value should be within the range 0 to 255, where 0 represents fully transparent
    /// and 255 represents fully opaque.
    /// </summary>
    /// <remarks>
    /// To set the transparency as a value from 0 to 1, use the <see cref="WithOpacity"/> method.
    /// </remarks>
    /// <returns>A new color instance with the adjusted alpha transparency.</returns>
    public Color WithAlpha(byte alpha)
    {
        var newHex = (Hex & 0x00FFFFFF) | ((uint)alpha << 24);
        return new Color(newHex);
    }
    
    /// <summary>
    /// Creates a new color instance with the specified opacity. The red, green and blue components stay the same.
    /// </summary>
    /// <param name="opacity">
    /// A value from 0 (fully transparent) to 1 (fully opaque). For example, the value 0.5 gives a half-transparent color.
    /// </param>
    /// <remarks>
    /// To set the transparency as a number from 0 to 255, use the <see cref="WithAlpha(byte)"/> method.
    /// </remarks>
    /// <returns>A new color instance with the adjusted opacity.</returns>
    public Color WithOpacity(float opacity)
    {
        // written this way to reject also the NaN value
        if (!(opacity >= 0 && opacity <= 1))
            throw new ArgumentOutOfRangeException(nameof(opacity), "The opacity must be a value from 0 to 1.");
        
        var alpha = (byte)(255 * opacity);
        return WithAlpha(alpha);
    }
    
    /// <summary>
    /// Creates a new color instance with the specified alpha transparency value.
    /// The alpha value should be within the range 0 to 1, where 0 represents fully transparent
    /// and 1 represents fully opaque.
    /// </summary>
    /// <returns>A new color instance with the adjusted alpha transparency.</returns>
    [Obsolete("This overload has been deprecated since version 2026.12. Please use the WithOpacity method, for example WithOpacity(0.5f). If the value is a number from 0 to 255, convert it to the byte type instead, for example WithAlpha((byte)value).")]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    [ExcludeFromCodeCoverage]
    public Color WithAlpha(float alpha)
    {
        if (!(alpha >= 0 && alpha <= 1))
            throw new ArgumentOutOfRangeException(nameof(alpha), "Alpha value must be between 0 and 1.");
        
        var newAlpha = (byte)(255 * alpha);
        return WithAlpha(newAlpha);
    }

    /// <summary>
    /// Creates a new color instance from a hex string representation.
    /// The string should follow the formats: #RGB, #ARGB, #RRGGBB, or #AARRGGBB.
    /// The hash sign is optional; for example: RGB, ARGB, RRGGBB, or AARRGGBB are also valid.
    /// </summary>
    /// <remarks>
    /// The alpha component comes first (<c>#AARRGGBB</c>). This order is different from CSS, where the alpha component comes last (<c>#RRGGBBAA</c>).
    /// For example, <c>#80FF0000</c> is a half-transparent red color.
    /// </remarks>
    /// <param name="hex">The hex string representing the color.</param>
    /// <returns>A new color instance created from the hex string.</returns>
    public static Color FromHex(string hex)
    {
        return ColorParser.ParseColorHex(hex);
    }

    /// <summary>
    /// Creates a new color instance given the red, green, and blue component values.
    /// Each component should be within the range 0 to 255.
    /// </summary>
    public static Color FromRGB(byte red, byte green, byte blue)
    {
        return FromARGB(255, red, green, blue);
    }

    /// <summary>
    /// Creates a new color instance from the specified alpha, red, green, and blue component values.
    /// Each component should be within the range 0 to 255.
    /// </summary>
    public static Color FromARGB(byte alpha, byte red, byte green, byte blue)
    {
        return new Color((uint) (alpha << 24 | red << 16 | green << 8 | blue));
    }
    
    /// <summary>
    /// Converts the color to its hex text representation. See the <see cref="ToString"/> method.
    /// </summary>
    public static implicit operator string(Color color)
    {
        return color.ToString();
    }
    
    /// <summary>
    /// Creates a color from a hex text, for example <c>"#FF8800"</c>. See the <see cref="FromHex"/> method for supported formats.
    /// </summary>
    /// <remarks>
    /// The alpha component comes first (<c>#AARRGGBB</c>). This order is different from CSS, where the alpha component comes last (<c>#RRGGBBAA</c>).
    /// </remarks>
    public static implicit operator Color(string hex)
    {
        return FromHex(hex);
    }
    
    /// <summary>
    /// Converts the color to a single number in the ARGB format: <c>0xAARRGGBB</c>.
    /// </summary>
    public static implicit operator uint(Color color)
    {
        return color.Hex;
    }
    
    /// <summary>
    /// Creates a color from a number in the ARGB format (<c>0xAARRGGBB</c>) or in the RGB format (<c>0xRRGGBB</c>).
    /// </summary>
    /// <remarks>
    /// <para>A number not greater than <c>0xFFFFFF</c> is treated as the RGB format and gives a fully opaque color. For example, <c>0xFF8800</c> is a solid orange color.</para>
    /// <para>For this reason, this conversion cannot create a color whose alpha component is zero. To get a fully transparent color, use <c>Colors.Transparent</c>, the <see cref="WithAlpha(byte)"/> method or the <see cref="Color(uint)"/> constructor.</para>
    /// </remarks>
    public static implicit operator Color(uint hex)
    {
        if (hex <= 0x00FFFFFF) 
            hex |= 0xFF000000;
        
        return new Color(hex);
    }

    /// <summary>
    /// Returns the color in hex notation: <c>#RRGGBB</c> when the color is fully opaque, and <c>#AARRGGBB</c> otherwise.
    /// </summary>
    public override string ToString()
    {
        if (Alpha == 0xFF)
            return $"#{Red:X2}{Green:X2}{Blue:X2}";
        
        return $"#{Alpha:X2}{Red:X2}{Green:X2}{Blue:X2}";
    }
}