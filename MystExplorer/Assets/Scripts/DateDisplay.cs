using UnityEngine;

/// The planetarium's display: today's date, and the time of the scene. "DEC 30.2026 10:45 AM"
public class DateDisplay : MonoBehaviour
{
    public TimeOfDay time;
    public Renderer month, half; // half: AM or PM
    public Renderer[] day, year, hour, minute; // one per digit
    public Renderer[] marks; // the dots between them
    public Texture2D[] months, digits, halves;
    float glow = 1;
    int shown = -1;

    void Update()
    {
        int minutes = Mathf.FloorToInt(time.hour * 60) % 1440;
        var today = System.DateTime.Today;
        if (shown == minutes + today.DayOfYear * 1440) return;
        shown = minutes + today.DayOfYear * 1440;
        Show(today, minutes);
    }

    /// How brightly it shines, from 0 to 1.
    public void Dim(float to)
    {
        glow = to;
        foreach (var r in day) Shine(r);
        foreach (var r in year) Shine(r);
        foreach (var r in hour) Shine(r);
        foreach (var r in minute) Shine(r);
        foreach (var r in marks) Shine(r);
        Shine(month); Shine(half);
    }

    void Shine(Renderer place)
    {
        var look = new MaterialPropertyBlock();
        place.GetPropertyBlock(look);
        look.SetColor("emissiveFactor", place.sharedMaterial.GetColor("emissiveFactor") * glow);
        place.SetPropertyBlock(look);
    }

    public void Show(System.DateTime date, int minutes)
    {
        Put(month, months[date.Month - 1]);
        Number(day, date.Day);
        Number(year, date.Year);
        Number(hour, (minutes / 60 + 11) % 12 + 1);
        Number(minute, minutes % 60);
        Put(half, halves[minutes < 720 ? 0 : 1]);
    }

    void Number(Renderer[] places, int value)
    {
        for (int i = places.Length - 1; i >= 0; i--, value /= 10) Put(places[i], digits[value % 10]);
    }

    static void Put(Renderer place, Texture2D picture)
    {
        var look = new MaterialPropertyBlock();
        place.GetPropertyBlock(look); // keeps how brightly it shines
        look.SetTexture("baseColorTexture", picture);
        look.SetTexture("emissiveTexture", picture); // it glows
        place.SetPropertyBlock(look);
    }
}
