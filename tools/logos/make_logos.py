"""Erzeugt die fiktiven Herstellerlogos (docs/features/hardware-catalog/design.md) als SVG.

python tools/logos/make_logos.py  ->  docs/features/hardware-catalog/logos/<id>.svg + overview.html
Toon-Stil wie die Modelle: Palettenfarben aus docs/MODELLE.md 2.5, dicke Umrisse in `tinte`.
Keine Ähnlichkeit zu echten Marken (D-003).
"""
from html import escape
from pathlib import Path

OUT = Path(__file__).resolve().parents[2] / "docs" / "features" / "hardware-catalog" / "logos"
INK = "#1E1B2E"
S = f'stroke="{INK}" stroke-width="3" stroke-linejoin="round" stroke-linecap="round"'


def pins(x0, y0, n, dx, dy, w, h, fill="#E8B730"):
    return "".join(f'<rect x="{x0 + i * dx}" y="{y0 + i * dy}" width="{w}" height="{h}" rx="1" fill="{fill}" {S}/>'
                   for i in range(n))


# id: (Name, Slogan, Schriftfarbe, Icon-SVG im Feld 0..80)
BRANDS = {
    "taktwerk": ("Taktwerk", "Im Takt seit gestern.", "#4F7CAC",
                 pins(22, 4, 4, 11, 0, 6, 10) + pins(22, 66, 4, 11, 0, 6, 10)
                 + pins(4, 22, 4, 0, 11, 10, 6) + pins(66, 22, 4, 0, 11, 10, 6)
                 + f'<rect x="12" y="12" width="56" height="56" rx="9" fill="#4F7CAC" {S}/>'
                 f'<polygon points="40,19 57,62 23,62" fill="#E6D8B5" {S}/>'
                 f'<line x1="40" y1="58" x2="51" y2="27" stroke="{INK}" stroke-width="4" stroke-linecap="round"/>'
                 f'<circle cx="48" cy="35" r="5" fill="#E8B730" {S}/>'),
    "silibaer": ("Silibär", "Stark. Warm. Kuschelig.", "#E8742A",
                 pins(21, 64, 4, 11, 0, 6, 11)
                 + f'<circle cx="20" cy="20" r="11" fill="#E8742A" {S}/><circle cx="60" cy="20" r="11" fill="#E8742A" {S}/>'
                 f'<rect x="10" y="16" width="60" height="52" rx="24" fill="#E8742A" {S}/>'
                 f'<circle cx="29" cy="38" r="4.5" fill="{INK}"/><circle cx="51" cy="38" r="4.5" fill="{INK}"/>'
                 f'<ellipse cx="40" cy="53" rx="12" ry="9" fill="#F2C9A0" {S}/>'
                 f'<ellipse cx="40" cy="49" rx="4.5" ry="3" fill="{INK}"/>'),
    "platinenfreunde": ("Platinenfreunde", "Gut verbunden.", "#2E9E5B",
                        f'<rect x="6" y="6" width="68" height="68" rx="14" fill="#2E9E5B" {S}/>'
                        '<path d="M40 63 L17 40 A12 12 0 0 1 40 21 A12 12 0 0 1 63 40 Z" fill="none" '
                        'stroke="#E8B730" stroke-width="6" stroke-linejoin="round"/>'
                        + "".join(f'<circle cx="{x}" cy="{y}" r="5" fill="#C7CED6" {S}/>'
                                  for x, y in [(17, 40), (63, 40), (40, 63), (40, 21)])),
    "grundplatte": ("Grundplatte AG", "Steht. Seit 1987.", "#1F6E45",
                    f'<rect x="8" y="58" width="64" height="14" rx="3" fill="#1F6E45" {S}/>'
                    + "".join(f'<rect x="{x}" y="28" width="11" height="30" fill="#C7CED6" {S}/>' for x in (15, 34.5, 54))
                    + f'<polygon points="6,28 40,8 74,28" fill="#1F6E45" {S}/>'),
    "merkwuerdig": ("Merkwürdig", "Wir vergessen nichts. Fast.", "#6A4C93",
                    f'<rect x="6" y="36" width="68" height="26" rx="4" fill="#2E9E5B" {S}/>'
                    + "".join(f'<rect x="{x}" y="41" width="11" height="13" rx="1.5" fill="#2F2F3A"/>' for x in (12, 26, 43, 57))
                    + f'<rect x="10" y="62" width="60" height="7" fill="#E8B730" {S}/>'
                    f'<circle cx="40" cy="22" r="9" fill="none" stroke="#6A4C93" stroke-width="6"/>'
                    f'<path d="M40 31 L30 46 M40 31 L50 46" stroke="#6A4C93" stroke-width="6" stroke-linecap="round"/>'),
    "rotorama": ("Rotorama", "Dreht sich um Ihre Daten.", "#D9473F",
                 f'<circle cx="42" cy="40" r="29" fill="#C7CED6" {S}/>'
                 f'<circle cx="42" cy="40" r="10" fill="#A7B0BA" {S}/><circle cx="42" cy="40" r="3" fill="{INK}"/>'
                 f'<line x1="66" y1="16" x2="50" y2="34" stroke="#D9473F" stroke-width="6" stroke-linecap="round"/>'
                 f'<circle cx="66" cy="16" r="5" fill="#D9473F" {S}/>'
                 '<path d="M10 30 A34 34 0 0 0 10 50" fill="none" stroke="#D9473F" stroke-width="4" stroke-linecap="round"/>'
                 '<path d="M5 24 A42 42 0 0 0 5 56" fill="none" stroke="#D9473F" stroke-width="3" stroke-linecap="round"/>'),
    "blitzbirne": ("Blitzbirne", "Schneller als gedacht.", "#C9A030",
                   f'<rect x="29" y="52" width="22" height="18" rx="3" fill="#A7B0BA" {S}/>'
                   f'<line x1="30" y1="58" x2="50" y2="58" {S}/><line x1="30" y1="64" x2="50" y2="64" {S}/>'
                   f'<circle cx="40" cy="31" r="24" fill="#F2C14E" {S}/>'
                   f'<polygon points="44,12 29,35 39,35 34,52 52,26 42,26" fill="#FFFFFF" {S}/>'),
    "saftladen": ("Saftladen", "Strom zum kleinen Preis.", "#D9473F",
                  f'<line x1="50" y1="22" x2="60" y2="3" stroke="#F4EEDD" stroke-width="7" stroke-linecap="round"/>'
                  f'<line x1="50" y1="22" x2="60" y2="3" stroke="{INK}" stroke-width="2"/>'
                  f'<rect x="17" y="20" width="46" height="54" rx="5" fill="#D9473F" {S}/>'
                  f'<polygon points="44,28 28,50 39,50 34,68 54,42 43,42" fill="#F2C14E" {S}/>'),
    "gleichrichter": ("Gleichrichter & Söhne", "Ruhige Spannung seit Generationen.", "#4E7A42",
                      f'<path d="M40 6 L70 17 L66 50 Q58 66 40 75 Q22 66 14 50 L10 17 Z" fill="#6E9E5E" {S}/>'
                      '<path d="M18 40 Q24 24 30 40 T42 40 L62 40" fill="none" stroke="#E8B730" '
                      'stroke-width="6" stroke-linecap="round" stroke-linejoin="round"/>'),
    "paketbote": ("Paketbote", "Kommt an. Meistens pünktlich.", "#E07A12",
                  "".join(f'<line x1="{x}" y1="{y}" x2="{x + 12}" y2="{y}" {S}/>' for x, y in [(3, 34), (8, 44), (3, 54)])
                  + f'<rect x="22" y="24" width="52" height="38" rx="4" fill="#FF8C1A" {S}/>'
                  f'<path d="M22 26 L48 46 L74 26" fill="none" {S}/>'),
    "kistenkoenig": ("Kistenkönig", "Die Kiste ist der König.", "#4F7CAC",
                     f'<rect x="22" y="26" width="36" height="48" rx="4" fill="#4F7CAC" {S}/>'
                     f'<circle cx="40" cy="40" r="6" fill="#F4EEDD" {S}/>'
                     + "".join(f'<line x1="30" y1="{y}" x2="50" y2="{y}" {S}/>' for y in (56, 62, 68))
                     + f'<polygon points="20,26 24,6 32,17 40,3 48,17 56,6 60,26" fill="#E8B730" {S}/>'),
    "schrankwand": ("Schrankwand Systems", "Ordnung muss sein.", "#2F2F3A",
                    f'<rect x="14" y="4" width="52" height="72" rx="4" fill="#2F2F3A" {S}/>'
                    + "".join(f'<rect x="19" y="{y}" width="42" height="16" rx="2" fill="#A7B0BA" {S}/>'
                              f'<circle cx="54" cy="{y + 8}" r="3.5" fill="#3BE36B" {S}/>' for y in (10, 31, 52))),
    # Netzwerkgeräte (D-029)
    "funkloch": ("Funkloch", "Wir haben Empfang. Meistens.", "#FF8C1A",
                 '<path d="M14 22 A30 30 0 0 1 40 8" fill="none" stroke="#FF8C1A" stroke-width="5" stroke-linecap="round"/>'
                 '<path d="M50 9 A30 30 0 0 1 66 22" fill="none" stroke="#FF8C1A" stroke-width="5" stroke-linecap="round"/>'
                 '<path d="M24 28 A18 18 0 0 1 56 28" fill="none" stroke="#FF8C1A" stroke-width="5" '
                 'stroke-linecap="round" stroke-dasharray="6 7"/>'
                 f'<line x1="22" y1="50" x2="18" y2="30" {S}/><line x1="58" y1="50" x2="70" y2="36" {S}/>'
                 f'<circle cx="18" cy="30" r="4" fill="#FF8C1A" {S}/><circle cx="70" cy="36" r="4" fill="#FF8C1A" {S}/>'
                 f'<rect x="8" y="48" width="64" height="24" rx="8" fill="#F7F4EA" {S}/>'
                 f'<rect x="8" y="48" width="64" height="7" rx="3" fill="#FF8C1A" {S}/>'
                 + "".join(f'<circle cx="{x}" cy="64" r="2.8" fill="#3BE36B" {S}/>' for x in (20, 31, 42))
                 + f'<circle cx="60" cy="64" r="2.8" fill="#FF3B3B" {S}/>'),
    "weichensteller": ("Weichensteller", "Wir stellen die Weichen.", "#2A4673",
                       f'<rect x="4" y="6" width="72" height="68" rx="12" fill="#2A4673" {S}/>'
                       + "".join(f'<rect x="{x}" y="44" width="5" height="22" rx="1" fill="#A7B0BA"/>'
                                 for x in (12, 24, 36, 48, 60))
                       + '<path d="M8 50 L72 50 M8 60 L72 60" stroke="#F4EEDD" stroke-width="4" stroke-linecap="round"/>'
                       '<path d="M30 50 Q50 46 70 22 M42 60 Q60 52 74 34" fill="none" stroke="#E8B730" '
                       'stroke-width="4" stroke-linecap="round"/>'
                       f'<line x1="18" y1="36" x2="26" y2="16" stroke="{INK}" stroke-width="5" stroke-linecap="round"/>'
                       f'<circle cx="26" cy="16" r="5" fill="#D9473F" {S}/><rect x="12" y="34" width="14" height="6" rx="2" fill="#A7B0BA" {S}/>'),
    "knotenpunkt": ("Knotenpunkt AG", "Alles läuft über uns.", "#43474F",
                    f'<rect x="6" y="6" width="68" height="68" rx="6" fill="#43474F" {S}/>'
                    + "".join(f'<line x1="40" y1="40" x2="{x}" y2="{y}" stroke="#C7CED6" stroke-width="4"/>'
                              for x, y in [(18, 18), (62, 18), (18, 62), (62, 62)])
                    + "".join(f'<rect x="{x - 6}" y="{y - 6}" width="12" height="12" rx="2" fill="#C7CED6" {S}/>'
                              for x, y in [(18, 18), (62, 18), (18, 62), (62, 62)])
                    + f'<rect x="29" y="29" width="22" height="22" rx="3" fill="#FFD23F" {S}/>'),
}


def svg(name, slogan, color, icon):
    w = 100 + int(max(len(name) * 18.5, len(slogan) * 6.8))  # grobe Textbreite (Arial Black)
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} 80" width="{w * 2}" height="160">'
            f'<g>{icon}</g>'
            f'<text x="90" y="44" font-family="Arial Rounded MT Bold, Arial Black, Arial, sans-serif" '
            f'font-size="27" font-weight="900" fill="{color}" stroke="{INK}" stroke-width="1.2" '
            f'paint-order="stroke">{escape(name)}</text>'
            f'<text x="91" y="64" font-family="Arial, sans-serif" font-size="12" font-style="italic" '
            f'fill="#5B5A5E">{escape(slogan)}</text></svg>\n')


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    cards = []
    for bid, (name, slogan, color, icon) in BRANDS.items():
        (OUT / f"{bid}.svg").write_text(svg(name, slogan, color, icon), encoding="utf-8")
        cards.append(f'<div><img src="{bid}.svg"></div>')
    (OUT / "overview.html").write_text(
        '<!DOCTYPE html><meta charset="utf-8"><title>RackRise Hersteller</title>'
        '<style>body{margin:0;padding:24px;background:#F7F4EA;display:grid;grid-template-columns:1fr 1fr;gap:18px}'
        'div{background:#fff;border:3px solid #1E1B2E;border-radius:14px;padding:10px;display:flex;align-items:center}'
        'img{height:80px;max-width:100%}</style>' + "".join(cards), encoding="utf-8")
    print(f"{len(BRANDS)} Logos -> {OUT}")


if __name__ == "__main__":
    main()
