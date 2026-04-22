
import sys
from pathlib import Path

sys.path.insert(0, str((Path.cwd() / '.vendor').resolve()))

from pptx import Presentation
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_AUTO_SHAPE_TYPE, MSO_CONNECTOR
from pptx.enum.text import PP_ALIGN, MSO_VERTICAL_ANCHOR
from pptx.util import Inches, Pt


def zh(value: str) -> str:
    if "\\u" in value or "\\x" in value:
        return value.encode("ascii").decode("unicode_escape")
    return value


prs = Presentation()
prs.slide_width = Inches(13.333)
prs.slide_height = Inches(7.5)

PALETTE = {
    "bg": RGBColor(250, 245, 239),
    "bg_soft": RGBColor(244, 236, 228),
    "panel": RGBColor(255, 251, 247),
    "panel_soft": RGBColor(248, 239, 232),
    "primary": RGBColor(170, 92, 63),
    "primary_dark": RGBColor(117, 60, 44),
    "ink": RGBColor(52, 41, 36),
    "muted": RGBColor(116, 99, 91),
    "line": RGBColor(219, 203, 190),
    "sage": RGBColor(141, 163, 145),
    "accent": RGBColor(225, 171, 104),
    "navy": RGBColor(68, 90, 111),
    "white": RGBColor(255, 255, 255),
}
FONT = "Microsoft YaHei"


prs.core_properties.title = zh("\\u7b80\\u6d01 PC \\u5546\\u57ce\\u9879\\u76ee\\u6c47\\u62a5")
prs.core_properties.subject = zh("\\u5546\\u57ce\\u9879\\u76ee\\u6c47\\u62a5 PPT")
prs.core_properties.author = "Codex"
prs.core_properties.company = "OpenAI"


def set_bg(slide, color):
    fill = slide.background.fill
    fill.solid()
    fill.fore_color.rgb = color


def add_shape(slide, shape_type, x, y, w, h, fill, line=None, radius=False):
    shape = slide.shapes.add_shape(shape_type, Inches(x), Inches(y), Inches(w), Inches(h))
    shape.fill.solid()
    shape.fill.fore_color.rgb = fill
    shape.line.color.rgb = line or fill
    if line is None:
        shape.line.fill.background()
    return shape


def add_text(slide, text, x, y, w, h, *, size=18, color=None, bold=False, font=FONT,
             align=PP_ALIGN.LEFT, valign=MSO_VERTICAL_ANCHOR.TOP, margin=0.08,
             italic=False):
    box = slide.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    tf = box.text_frame
    tf.word_wrap = True
    tf.vertical_anchor = valign
    tf.margin_left = Inches(margin)
    tf.margin_right = Inches(margin)
    tf.margin_top = Inches(margin)
    tf.margin_bottom = Inches(margin)
    p = tf.paragraphs[0]
    p.alignment = align
    run = p.add_run()
    run.text = text
    run.font.name = font
    run.font.size = Pt(size)
    run.font.bold = bold
    run.font.italic = italic
    run.font.color.rgb = color or PALETTE["ink"]
    return box


def add_title_band(slide, index_text, title_text):
    add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, 0.55, 0.4, 1.65, 0.42, PALETTE["primary_dark"])
    add_text(slide, index_text, 0.75, 0.47, 1.2, 0.25, size=12, color=PALETTE["white"], bold=True)
    add_text(slide, title_text, 0.7, 1.0, 7.0, 0.55, size=26, color=PALETTE["ink"], bold=True)
    add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, 10.75, 0.42, 1.75, 0.18, PALETTE["accent"])
    add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, 12.0, 0.72, 0.5, 0.1, PALETTE["sage"])


def add_card(slide, x, y, w, h, *, fill=None, title=None, body=None, accent=None, title_size=18, body_size=13):
    fill = fill or PALETTE["panel"]
    add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, x, y, w, h, fill, line=PALETTE["line"])
    if accent:
        add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, x + 0.22, y + 0.22, 0.42, 0.1, accent)
    if title:
        add_text(slide, title, x + 0.22, y + 0.28, w - 0.44, 0.42, size=title_size, color=PALETTE["ink"], bold=True)
    if body:
        add_text(slide, body, x + 0.22, y + 0.78, w - 0.44, h - 1.0, size=body_size, color=PALETTE["muted"])


def add_bullets(slide, items, x, y, w, *, gap=0.42, size=15, color=None, bullet_color=None):
    color = color or PALETTE["ink"]
    bullet_color = bullet_color or PALETTE["primary"]
    for i, item in enumerate(items):
        top = y + i * gap
        add_text(slide, "-", x, top, 0.2, 0.2, size=size, color=bullet_color, bold=True)
        add_text(slide, item, x + 0.18, top - 0.01, w - 0.18, 0.28, size=size, color=color)


def add_stat(slide, x, y, w, h, value, label, tone):
    add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, x, y, w, h, tone)
    add_text(slide, value, x + 0.2, y + 0.16, w - 0.4, 0.42, size=26, color=PALETTE["white"], bold=True)
    add_text(slide, label, x + 0.2, y + 0.62, w - 0.4, 0.26, size=11, color=PALETTE["white"])


slide = prs.slides.add_slide(prs.slide_layouts[6])
set_bg(slide, PALETTE["bg"])
add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, 0.45, 0.45, 7.5, 6.55, PALETTE["primary_dark"])
add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, 7.55, 0.45, 5.2, 6.55, PALETTE["panel"])
add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, 7.95, 0.85, 1.1, 0.26, PALETTE["accent"])
add_shape(slide, MSO_AUTO_SHAPE_TYPE.OVAL, 6.95, 0.95, 1.25, 1.25, PALETTE["accent"])
add_shape(slide, MSO_AUTO_SHAPE_TYPE.OVAL, 11.25, 5.25, 0.9, 0.9, PALETTE["sage"])
add_text(slide, zh("\\u7b80\\u6d01 PC"), 0.9, 1.0, 2.7, 0.55, size=30, color=PALETTE["accent"], bold=True)
add_text(slide, zh("\\u5546\\u57ce\\u9879\\u76ee\\u6c47\\u62a5"), 0.9, 1.7, 5.6, 0.9, size=28, color=PALETTE["white"], bold=True)
add_text(slide, "Blazor WASM + ASP.NET Core Web API + PostgreSQL", 0.95, 2.78, 5.5, 0.4, size=13, color=RGBColor(231, 217, 209))
add_text(slide, zh("\\u56f4\\u7ed5\\u6bcd\\u5a74\\u4e0e\\u513f\\u7ae5\\u7528\\u54c1\\u573a\\u666f\\u8bbe\\u8ba1\\uff0c\\u5b8c\\u6210\\u4ece\\u5546\\u54c1\\u6d4f\\u89c8\\u3001\\u7b5b\\u9009\\u5230\\u6536\\u85cf\\u3001\\u8d2d\\u7269\\u8f66\\u4e0e\\u767b\\u5f55\\u8ba4\\u8bc1\\u7684\\u5b8c\\u6574\\u95ed\\u73af\\u3002"), 0.95, 3.35, 5.75, 1.15, size=18, color=RGBColor(247, 238, 232))
add_text(slide, zh("\\u6c47\\u62a5\\u7ed3\\u6784"), 8.02, 1.22, 2.4, 0.3, size=13, color=PALETTE["primary_dark"], bold=True)
cover_items = [
    zh("\\u9879\\u76ee\\u521b\\u5efa\\u6d41\\u7a0b"),
    zh("\\u6574\\u4f53\\u67b6\\u6784\\u4e0e\\u5206\\u5c42"),
    zh("\\u524d\\u540e\\u7aef\\u5982\\u4f55\\u8fde\\u63a5"),
    zh("\\u63a5\\u53e3\\u8054\\u8c03\\u4e0e\\u6f14\\u793a\\u8def\\u5f84"),
]
for idx, item in enumerate(cover_items, 1):
    y = 1.75 + idx * 0.8
    add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, 8.0, y, 4.0, 0.58, PALETTE["panel_soft"], line=PALETTE["line"])
    add_text(slide, f"0{idx}", 8.2, y + 0.11, 0.55, 0.2, size=11, color=PALETTE["primary"], bold=True)
    add_text(slide, item, 8.8, y + 0.08, 2.95, 0.24, size=14, color=PALETTE["ink"], bold=True)
add_text(slide, "Mellow Market", 8.05, 6.02, 2.2, 0.24, size=11, color=PALETTE["muted"], bold=True)
add_text(slide, zh("\\u57fa\\u4e8e .NET 9 \\u7684\\u7b80\\u6d01\\u5546\\u57ce\\u6c47\\u62a5\\u7248\\u3002"), 8.05, 6.27, 4.1, 0.35, size=12, color=PALETTE["muted"])

slide = prs.slides.add_slide(prs.slide_layouts[6])
set_bg(slide, PALETTE["bg"])
add_title_band(slide, "01", zh("\\u9879\\u76ee\\u76ee\\u6807\\u4e0e\\u5f53\\u524d\\u6210\\u679c"))
add_card(slide, 0.72, 1.65, 4.15, 2.15, fill=PALETTE["panel"], accent=PALETTE["primary"], title=zh("\\u9879\\u76ee\\u5b9a\\u4f4d"), body=zh("\\u642d\\u5efa\\u4e00\\u4e2a\\u754c\\u9762\\u7b80\\u6d01\\u3001\\u6570\\u636e\\u771f\\u5b9e\\u3001\\u9002\\u5408 PC \\u6c47\\u62a5\\u4e0e\\u6f14\\u793a\\u7684\\u6bcd\\u5a74\\u513f\\u7ae5\\u5546\\u57ce\\u7cfb\\u7edf\\u3002"), title_size=20, body_size=15)
add_stat(slide, 5.08, 1.65, 2.1, 1.0, "3", zh("\\u524d\\u540e\\u7aef / \\u5171\\u4eab\\u5951\\u7ea6 / \\u6570\\u636e\\u5e93"), PALETTE["primary"])
add_stat(slide, 7.38, 1.65, 2.1, 1.0, "4+", zh("\\u641c\\u7d22\\u3001\\u4ef7\\u683c\\u7b5b\\u9009\\u3001\\u6536\\u85cf\\u3001\\u8d2d\\u7269\\u8f66"), PALETTE["navy"])
add_stat(slide, 9.68, 1.65, 2.1, 1.0, "100%", zh("\\u771f\\u5b9e PostgreSQL \\u6570\\u636e\\u652f\\u6491"), PALETTE["sage"])
add_card(slide, 5.08, 2.82, 6.7, 0.98, fill=PALETTE["panel_soft"], title=zh("\\u5f53\\u524d\\u6210\\u679c"), body=zh("\\u5df2\\u5b8c\\u6210\\u5546\\u54c1\\u5c55\\u793a\\u3001\\u5206\\u7c7b\\u5207\\u6362\\u3001\\u5206\\u9875\\u3001\\u641c\\u7d22\\u3001\\u4ef7\\u683c\\u7b5b\\u9009\\u3001\\u6536\\u85cf\\u3001\\u8d2d\\u7269\\u8f66\\u3001\\u767b\\u5f55\\u4e0e\\u5e93\\u5b58\\u6821\\u9a8c\\u95ed\\u73af\\u3002"), title_size=17, body_size=13)
add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, 0.72, 4.15, 11.82, 2.45, PALETTE["primary_dark"])
add_text(slide, zh("\\u4e1a\\u52a1\\u4eae\\u70b9"), 1.0, 4.45, 2.0, 0.3, size=16, color=PALETTE["accent"], bold=True)
add_bullets(slide, [
    zh("\\u5546\\u54c1\\u6570\\u636e\\u771f\\u5b9e\\u843d\\u5728 PostgreSQL \\u4e2d\\uff0c\\u4e0d\\u662f\\u524d\\u7aef\\u5199\\u6b7b\\u6570\\u636e\\u3002"),
    zh("\\u6536\\u85cf\\u4e0e\\u8d2d\\u7269\\u8f66\\u5747\\u4e0e\\u767b\\u5f55\\u7528\\u6237\\u7ed1\\u5b9a\\uff0c\\u5177\\u5907\\u7528\\u6237\\u9694\\u79bb\\u80fd\\u529b\\u3002"),
    zh("\\u5546\\u54c1\\u652f\\u6301\\u5206\\u7c7b\\u3001\\u641c\\u7d22\\u3001\\u4ef7\\u683c\\u7b5b\\u9009\\u4e0e\\u5206\\u9875\\u8054\\u52a8\\u3002"),
    zh("\\u5e93\\u5b58\\u6821\\u9a8c\\u5728\\u540e\\u7aef\\u7edf\\u4e00\\u63a7\\u5236\\uff0c\\u524d\\u7aef\\u53ea\\u8d1f\\u8d23\\u5c55\\u793a\\u4e0e\\u63d0\\u793a\\u3002"),
], 1.0, 4.95, 10.8, gap=0.46, size=15, color=RGBColor(246, 238, 233), bullet_color=PALETTE["accent"])

slide = prs.slides.add_slide(prs.slide_layouts[6])
set_bg(slide, PALETTE["bg"])
add_title_band(slide, "02", zh("\\u9879\\u76ee\\u6574\\u4f53\\u67b6\\u6784"))
add_text(slide, zh("\\u7cfb\\u7edf\\u91c7\\u7528\\u524d\\u7aef\\u3001\\u540e\\u7aef\\u3001\\u5171\\u4eab\\u5951\\u7ea6\\u3001\\u6570\\u636e\\u5e93\\u56db\\u5c42\\u7ed3\\u6784\\u3002"), 0.72, 1.55, 6.8, 0.3, size=14, color=PALETTE["muted"])
layer_data = [
    (zh("Mall.Client"), zh("Blazor WebAssembly\\n\\u8d1f\\u8d23\\u9875\\u9762\\u5c55\\u793a\\u3001\\u72b6\\u6001\\u53d8\\u66f4\\u4e0e\\u7528\\u6237\\u4ea4\\u4e92\\u3002"), PALETTE["primary"]),
    (zh("Mall.Contracts"), zh("\\u5171\\u4eab DTO \\u4e0e Request/Response \\u6a21\\u578b\\n\\u4fdd\\u8bc1\\u524d\\u540e\\u7aef\\u5b57\\u6bb5\\u7edf\\u4e00\\u3002"), PALETTE["accent"]),
    (zh("Mall.Api"), zh("ASP.NET Core Web API\\n\\u8d1f\\u8d23\\u8ba4\\u8bc1\\u3001\\u5546\\u54c1\\u67e5\\u8be2\\u3001\\u6536\\u85cf\\u4e0e\\u8d2d\\u7269\\u8f66\\u4e1a\\u52a1\\u3002"), PALETTE["navy"]),
    (zh("PostgreSQL"), zh("\\u6301\\u4e45\\u5316\\u7528\\u6237\\u3001\\u5546\\u54c1\\u3001\\u6536\\u85cf\\u3001\\u8d2d\\u7269\\u8f66\\u4e0e\\u8ba4\\u8bc1\\u6570\\u636e\\u3002"), PALETTE["sage"]),
]
for idx, (title, body, tone) in enumerate(layer_data):
    top = 1.98 + idx * 1.12
    add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, 0.95, top, 4.65, 0.92, PALETTE["panel"], line=PALETTE["line"])
    add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, 0.95, top, 0.22, 0.92, tone)
    add_text(slide, title, 1.28, top + 0.14, 1.9, 0.25, size=18, color=PALETTE["ink"], bold=True)
    add_text(slide, body, 3.1, top + 0.12, 2.1, 0.45, size=11.5, color=PALETTE["muted"])
    if idx < len(layer_data) - 1:
        slide.shapes.add_connector(MSO_CONNECTOR.STRAIGHT, Inches(3.25), Inches(top + 0.92), Inches(3.25), Inches(top + 1.12)).line.color.rgb = PALETTE["line"]
add_card(slide, 6.2, 1.95, 6.0, 1.15, fill=PALETTE["panel"], accent=PALETTE["primary"], title=zh("\\u8bf7\\u6c42\\u94fe\\u8def"), body=zh("\\u6d4f\\u89c8\\u5668\\u9875\\u9762 -> HttpClient -> ASP.NET Core API -> EF Core -> PostgreSQL -> JSON DTO -> \\u9875\\u9762\\u6e32\\u67d3"), title_size=18, body_size=14)
add_card(slide, 6.2, 3.35, 2.75, 2.15, fill=PALETTE["panel_soft"], accent=PALETTE["accent"], title=zh("\\u524d\\u7aef\\u804c\\u8d23"), body=zh("\\u9875\\u9762\\u5c55\\u793a\\n\\u7528\\u6237\\u4ea4\\u4e92\\n\\u72b6\\u6001\\u53cd\\u9988\\n\\u8c03\\u7528 API"), title_size=18, body_size=14)
add_card(slide, 9.15, 3.35, 3.05, 2.15, fill=PALETTE["panel_soft"], accent=PALETTE["sage"], title=zh("\\u540e\\u7aef\\u804c\\u8d23"), body=zh("\\u9274\\u6743\\u4e0e\\u7528\\u6237\\u9694\\u79bb\\n\\u641c\\u7d22\\u3001\\u7b5b\\u9009\\u3001\\u5206\\u9875\\n\\u5e93\\u5b58\\u6821\\u9a8c\\u4e0e\\u9519\\u8bef\\u8fd4\\u56de"), title_size=18, body_size=14)
add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, 6.2, 5.85, 6.0, 0.6, PALETTE["primary_dark"])
add_text(slide, zh("\\u8fd9\\u79cd\\u5206\\u5c42\\u7ed3\\u6784\\u66f4\\u5b89\\u5168\\u3001\\u66f4\\u5229\\u4e8e\\u8054\\u8c03\\u4e0e\\u540e\\u7eed\\u6269\\u5c55\\u3002"), 6.45, 6.03, 5.4, 0.2, size=13, color=PALETTE["white"], bold=True)

slide = prs.slides.add_slide(prs.slide_layouts[6])
set_bg(slide, PALETTE["bg"])
add_title_band(slide, "03", zh("\\u9879\\u76ee\\u521b\\u5efa\\u6d41\\u7a0b"))
add_text(slide, zh("\\u4ece\\u7a7a\\u89e3\\u51b3\\u65b9\\u6848\\u51fa\\u53d1\\uff0c\\u6309\\u7167\\u201c\\u5148\\u642d\\u7ed3\\u6784\\uff0c\\u518d\\u63a5\\u6570\\u636e\\uff0c\\u540e\\u505a\\u4e1a\\u52a1\\u4e0e\\u524d\\u7aef\\u201d\\u7684\\u987a\\u5e8f\\u63a8\\u8fdb\\u3002"), 0.72, 1.55, 7.5, 0.3, size=14, color=PALETTE["muted"])
steps = [
    zh("\\u521b\\u5efa .NET \\u89e3\\u51b3\\u65b9\\u6848\\u548c 3 \\u4e2a\\u9879\\u76ee"),
    zh("\\u63a5\\u5165 EF Core + Npgsql \\u4e0e PostgreSQL"),
    zh("\\u5efa\\u7acb Identity + JWT \\u8ba4\\u8bc1\\u4f53\\u7cfb"),
    zh("\\u5b8c\\u6210\\u5546\\u54c1\\u9875\\u548c\\u5546\\u54c1\\u6570\\u636e\\u79cd\\u5b50"),
    zh("\\u6269\\u5c55\\u6536\\u85cf\\u3001\\u8d2d\\u7269\\u8f66\\u3001\\u641c\\u7d22\\u4e0e\\u7b5b\\u9009"),
    zh("\\u901a\\u8fc7 Swagger + \\u524d\\u7aef\\u9875\\u9762\\u5b8c\\u6210\\u8054\\u8c03\\u9a8c\\u8bc1"),
]
positions = [(0.9, 2.15), (4.45, 2.15), (8.0, 2.15), (0.9, 4.35), (4.45, 4.35), (8.0, 4.35)]
for idx, ((x, y), text) in enumerate(zip(positions, steps), 1):
    add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, x, y, 3.0, 1.45, PALETTE["panel"], line=PALETTE["line"])
    add_shape(slide, MSO_AUTO_SHAPE_TYPE.OVAL, x + 0.22, y + 0.2, 0.62, 0.62, PALETTE["primary"])
    add_text(slide, f"{idx:02d}", x + 0.38, y + 0.33, 0.28, 0.14, size=12, color=PALETTE["white"], bold=True, align=PP_ALIGN.CENTER)
    add_text(slide, text, x + 0.98, y + 0.22, 1.78, 0.72, size=15, color=PALETTE["ink"], bold=True)
    add_text(slide, zh("\\u9010\\u6b65\\u6269\\u5c55\\uff0c\\u4fdd\\u6301\\u7ed3\\u6784\\u6e05\\u6670\\u4e0e\\u53ef\\u6d4b\\u8bd5\\u6027\\u3002"), x + 0.98, y + 0.82, 1.75, 0.38, size=10.5, color=PALETTE["muted"])
slide.shapes.add_connector(MSO_CONNECTOR.STRAIGHT, Inches(3.93), Inches(2.86), Inches(4.45), Inches(2.86)).line.color.rgb = PALETTE["line"]
slide.shapes.add_connector(MSO_CONNECTOR.STRAIGHT, Inches(7.48), Inches(2.86), Inches(8.0), Inches(2.86)).line.color.rgb = PALETTE["line"]
slide.shapes.add_connector(MSO_CONNECTOR.STRAIGHT, Inches(1.85), Inches(3.6), Inches(1.85), Inches(4.35)).line.color.rgb = PALETTE["line"]
slide.shapes.add_connector(MSO_CONNECTOR.STRAIGHT, Inches(5.4), Inches(3.6), Inches(5.4), Inches(4.35)).line.color.rgb = PALETTE["line"]
slide.shapes.add_connector(MSO_CONNECTOR.STRAIGHT, Inches(8.95), Inches(3.6), Inches(8.95), Inches(4.35)).line.color.rgb = PALETTE["line"]
add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, 0.9, 6.22, 10.1, 0.55, PALETTE["panel_soft"], line=PALETTE["line"])
add_text(slide, zh("\\u5efa\\u7acb\\u65b9\\u5f0f\\u91c7\\u53d6\\u201c\\u4ece\\u67b6\\u6784\\u5230\\u4e1a\\u52a1\\u3001\\u518d\\u5230\\u4ea4\\u4e92\\u9a8c\\u8bc1\\u201d\\u7684\\u9012\\u8fdb\\u65b9\\u5f0f\\uff0c\\u4fbf\\u4e8e\\u540e\\u7eed\\u8bb2\\u89e3\\u9879\\u76ee\\u7684\\u5b8c\\u6574\\u94fe\\u8def\\u3002"), 1.18, 6.39, 9.5, 0.18, size=12.5, color=PALETTE["ink"])

slide = prs.slides.add_slide(prs.slide_layouts[6])
set_bg(slide, PALETTE["bg"])
add_title_band(slide, "04", zh("\\u524d\\u540e\\u7aef\\u5982\\u4f55\\u8fde\\u63a5"))
add_text(slide, zh("\\u8fd9\\u4e2a\\u9879\\u76ee\\u91c7\\u7528\\u6807\\u51c6\\u7684\\u524d\\u540e\\u7aef\\u5206\\u79bb\\u6a21\\u5f0f\\uff0c\\u800c\\u4e0d\\u662f\\u8ba9\\u524d\\u7aef\\u76f4\\u63a5\\u8fde\\u6570\\u636e\\u5e93\\u3002"), 0.72, 1.55, 7.4, 0.3, size=14, color=PALETTE["muted"])
chain_x = [0.95, 3.25, 5.65, 8.1, 10.55]
chain_titles = [zh("\\u524d\\u7aef\\u9875\\u9762"), "HttpClient", "Mall.Api", "EF Core", "PostgreSQL"]
chain_bodies = [
    zh("\\u9875\\u9762\\u5c55\\u793a\\n\\u7528\\u6237\\u64cd\\u4f5c"),
    zh("\\u53d1\\u8d77 API \\u8bf7\\u6c42"),
    zh("\\u9274\\u6743\\u3001\\u4e1a\\u52a1\\u5904\\u7406\\n\\u5c01\\u88c5 DTO"),
    zh("\\u5bf9\\u8c61\\u4e0e\\u6570\\u636e\\u5e93\\u6620\\u5c04"),
    zh("\\u6301\\u4e45\\u5316\\u4e1a\\u52a1\\u6570\\u636e"),
]
chain_tones = [PALETTE["primary"], PALETTE["accent"], PALETTE["navy"], PALETTE["sage"], PALETTE["primary_dark"]]
for idx, x in enumerate(chain_x):
    add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, x, 2.35, 1.75, 1.4, PALETTE["panel"], line=PALETTE["line"])
    add_shape(slide, MSO_AUTO_SHAPE_TYPE.OVAL, x + 0.58, 2.08, 0.55, 0.55, chain_tones[idx])
    add_text(slide, chain_titles[idx], x + 0.12, 2.7, 1.5, 0.25, size=14, color=PALETTE["ink"], bold=True, align=PP_ALIGN.CENTER)
    add_text(slide, chain_bodies[idx], x + 0.12, 3.0, 1.5, 0.45, size=10.5, color=PALETTE["muted"], align=PP_ALIGN.CENTER)
    if idx < len(chain_x) - 1:
        slide.shapes.add_connector(MSO_CONNECTOR.STRAIGHT, Inches(x + 1.75), Inches(3.05), Inches(chain_x[idx + 1]), Inches(3.05)).line.color.rgb = PALETTE["line"]
add_card(slide, 0.95, 4.35, 5.35, 1.65, fill=PALETTE["panel_soft"], accent=PALETTE["primary"], title=zh("\\u4e3a\\u4ec0\\u4e48\\u4e0d\\u80fd\\u8ba9\\u524d\\u7aef\\u76f4\\u8fde\\u6570\\u636e\\u5e93"), body=zh("1. \\u4f1a\\u66b4\\u9732\\u6570\\u636e\\u5e93\\u5730\\u5740\\u4e0e\\u8d26\\u53f7\\u5bc6\\u7801\\n2. \\u5e93\\u5b58\\u6821\\u9a8c\\u3001\\u7528\\u6237\\u6743\\u9650\\u3001\\u6536\\u85cf\\u5f52\\u5c5e\\u7b49\\u903b\\u8f91\\u65e0\\u6cd5\\u96c6\\u4e2d\\u63a7\\u5236\\n3. API \\u5c42\\u53ef\\u4ee5\\u7edf\\u4e00\\u505a\\u5206\\u9875\\u3001\\u7b5b\\u9009\\u3001\\u9519\\u8bef\\u54cd\\u5e94\\u4e0e\\u65e5\\u5fd7\\u8bb0\\u5f55"), title_size=17, body_size=13)
add_card(slide, 6.55, 4.35, 5.65, 1.65, fill=PALETTE["panel"], accent=PALETTE["sage"], title=zh("\\u8fde\\u63a5\\u6548\\u679c"), body=zh("\\u524d\\u7aef\\u83b7\\u53d6\\u7684\\u662f\\u540e\\u7aef\\u5df2\\u5904\\u7406\\u597d\\u7684 JSON \\u6570\\u636e\\uff0c\\u4f8b\\u5982\\u5546\\u54c1\\u5206\\u9875\\u5217\\u8868\\u3001\\u662f\\u5426\\u5df2\\u6536\\u85cf\\u3001\\u8d2d\\u7269\\u8f66\\u603b\\u6570\\u7b49\\u72b6\\u6001\\u3002"), title_size=17, body_size=13)

slide = prs.slides.add_slide(prs.slide_layouts[6])
set_bg(slide, PALETTE["bg"])
add_title_band(slide, "05", zh("\\u63a5\\u53e3\\u600e\\u4e48\\u8054\\u8c03"))
add_card(slide, 0.72, 1.65, 5.7, 4.95, fill=PALETTE["panel"], accent=PALETTE["primary"], title=zh("\\u6838\\u5fc3 API \\u5206\\u7ec4"), body=None, title_size=20)
api_groups = [
    zh("\\u8ba4\\u8bc1\\uff1aPOST /api/auth/register\\nPOST /api/auth/login"),
    zh("\\u5546\\u54c1\\uff1aGET /api/products?category=&keyword=&minPrice=&maxPrice=&page="),
    zh("\\u6536\\u85cf\\uff1aGET /api/favorites\\nPOST /api/favorites/{productId}\\nDELETE /api/favorites/{productId}"),
    zh("\\u8d2d\\u7269\\u8f66\\uff1aGET /api/cart\\nPOST /api/cart/items\\nPATCH /api/cart/items/{productId}\\nDELETE /api/cart/items/{productId}"),
]
for idx, block in enumerate(api_groups):
    add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, 1.0, 2.15 + idx * 0.92, 5.1, 0.72, PALETTE["panel_soft"], line=PALETTE["line"])
    add_text(slide, block, 1.18, 2.31 + idx * 0.92, 4.76, 0.36, size=12.2, color=PALETTE["ink"], bold=idx in (0,1))
add_card(slide, 6.72, 1.65, 5.65, 4.95, fill=PALETTE["primary_dark"], accent=PALETTE["accent"], title=zh("\\u8054\\u8c03\\u65b9\\u6cd5"), body=None, title_size=20)
steps2 = [
    zh("\\u5148\\u542f\\u52a8 PostgreSQL\\uff0c\\u786e\\u4fdd\\u6570\\u636e\\u5e93\\u53ef\\u7528\\u3002"),
    zh("\\u518d\\u542f\\u52a8 Mall.Api\\uff0c\\u5148\\u7528 Swagger \\u5355\\u72ec\\u9a8c\\u8bc1\\u63a5\\u53e3\\u3002"),
    zh("\\u767b\\u5f55\\u6210\\u529f\\u540e\\u68c0\\u67e5 JWT \\u662f\\u5426\\u80fd\\u6b63\\u5e38\\u8bbf\\u95ee\\u53d7\\u4fdd\\u62a4\\u63a5\\u53e3\\u3002"),
    zh("\\u6700\\u540e\\u542f\\u52a8 Mall.Client\\uff0c\\u8dd1\\u4e00\\u904d\\u5b8c\\u6574\\u6d41\\u7a0b\\uff1a\\u767b\\u5f55 -> \\u641c\\u7d22\\u7b5b\\u9009 -> \\u6536\\u85cf -> \\u52a0\\u8d2d -> \\u4fee\\u6539\\u6570\\u91cf\\u3002"),
]
for idx, item in enumerate(steps2, 1):
    y = 2.18 + (idx - 1) * 0.96
    add_shape(slide, MSO_AUTO_SHAPE_TYPE.OVAL, 6.98, y + 0.06, 0.46, 0.46, PALETTE["accent"])
    add_text(slide, str(idx), 7.12, y + 0.18, 0.18, 0.1, size=11, color=PALETTE["primary_dark"], bold=True, align=PP_ALIGN.CENTER)
    add_text(slide, item, 7.58, y, 4.35, 0.5, size=13.2, color=RGBColor(247, 238, 233))
add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, 6.98, 6.0, 4.7, 0.38, PALETTE["sage"])
add_text(slide, zh("\\u5148\\u6d4b API\\uff0c\\u518d\\u8dd1\\u9875\\u9762\\uff0c\\u6709\\u5229\\u4e8e\\u5feb\\u901f\\u5b9a\\u4f4d\\u95ee\\u9898\\u6240\\u5728\\u5c42\\u3002"), 7.12, 6.08, 4.38, 0.12, size=12.2, color=PALETTE["white"], bold=True)

slide = prs.slides.add_slide(prs.slide_layouts[6])
set_bg(slide, PALETTE["bg"])
add_title_band(slide, "06", zh("\\u6c47\\u62a5\\u65f6\\u7684\\u6f14\\u793a\\u8def\\u5f84\\u4e0e\\u603b\\u7ed3"))
add_card(slide, 0.72, 1.65, 4.0, 4.85, fill=PALETTE["primary_dark"], accent=PALETTE["accent"], title=zh("\\u5efa\\u8bae\\u6f14\\u793a\\u987a\\u5e8f"), body=None, title_size=20)
demo_steps = [
    zh("\\u542f\\u52a8 PostgreSQL -> Mall.Api -> Mall.Client"),
    zh("\\u4f7f\\u7528\\u6f14\\u793a\\u8d26\\u53f7\\u5b8c\\u6210\\u767b\\u5f55"),
    zh("\\u5728\\u5546\\u54c1\\u9875\\u8fdb\\u884c\\u641c\\u7d22\\u3001\\u5206\\u7c7b\\u548c\\u4ef7\\u683c\\u7b5b\\u9009"),
    zh("\\u6f14\\u793a\\u6536\\u85cf\\u3001\\u52a0\\u5165\\u8d2d\\u7269\\u8f66\\u3001\\u6570\\u91cf\\u4fee\\u6539"),
    zh("\\u8bf4\\u660e\\u4ece\\u9875\\u9762\\u5230 API \\u518d\\u5230\\u6570\\u636e\\u5e93\\u7684\\u6570\\u636e\\u6d41\\u3002"),
]
for idx, item in enumerate(demo_steps, 1):
    y = 2.15 + (idx - 1) * 0.72
    add_text(slide, f"0{idx}", 1.0, y, 0.42, 0.2, size=12, color=PALETTE["accent"], bold=True)
    add_text(slide, item, 1.48, y - 0.02, 2.85, 0.26, size=13.4, color=RGBColor(247, 238, 233))
add_card(slide, 5.02, 1.65, 3.4, 2.15, fill=PALETTE["panel"], accent=PALETTE["primary"], title=zh("\\u53ef\\u4ee5\\u5f3a\\u8c03\\u7684\\u4eae\\u70b9"), body=zh("\\u771f\\u5b9e PostgreSQL \\u6570\\u636e\\u843d\\u5e93\\nJWT \\u8ba4\\u8bc1\\u4e0e\\u7528\\u6237\\u9694\\u79bb\\n\\u5206\\u5c42\\u6e05\\u6670\\uff0c\\u4fbf\\u4e8e\\u6269\\u5c55\\u4e0e\\u8054\\u8c03"), title_size=18, body_size=14)
add_card(slide, 8.65, 1.65, 3.65, 2.15, fill=PALETTE["panel_soft"], accent=PALETTE["sage"], title=zh("\\u56de\\u7b54\\u95ee\\u9898\\u65f6\\u7684\\u5173\\u952e\\u70b9"), body=zh("\\u524d\\u7aef\\u4e0d\\u76f4\\u8fde\\u6570\\u636e\\u5e93\\uff0c\\u800c\\u662f\\u8c03 API\\nContracts \\u5c42\\u7528\\u6765\\u7edf\\u4e00 DTO\\nSwagger \\u5148\\u884c\\uff0c\\u5feb\\u901f\\u5b9a\\u4f4d\\u95ee\\u9898"), title_size=18, body_size=14)
add_shape(slide, MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE, 5.02, 4.22, 7.28, 2.28, PALETTE["panel"], line=PALETTE["line"])
add_text(slide, zh("\\u603b\\u7ed3"), 5.3, 4.48, 1.0, 0.2, size=16, color=PALETTE["primary"], bold=True)
add_text(slide, zh("\\u8fd9\\u4e2a\\u9879\\u76ee\\u867d\\u7136\\u89c4\\u6a21\\u4e0d\\u5927\\uff0c\\u4f46\\u5b8c\\u6574\\u5c55\\u793a\\u4e86\\u4e00\\u4e2a .NET \\u524d\\u540e\\u7aef\\u5206\\u79bb\\u5546\\u57ce\\u7684\\u5efa\\u8bbe\\u8fc7\\u7a0b\\uff1a\\u6570\\u636e\\u5e93\\u5efa\\u6a21\\u3001API \\u8bbe\\u8ba1\\u3001\\u524d\\u7aef\\u4ea4\\u4e92\\u4ee5\\u53ca\\u8054\\u8c03\\u95ed\\u73af\\u90fd\\u5df2\\u5b8c\\u6210\\u3002\\n\\n\\u5b83\\u9002\\u5408\\u7528\\u6765\\u4f53\\u73b0\\u5206\\u5c42\\u8bbe\\u8ba1\\u80fd\\u529b\\u3001\\u6570\\u636e\\u6301\\u4e45\\u5316\\u80fd\\u529b\\u3001\\u524d\\u540e\\u7aef\\u534f\\u4f5c\\u4e0e\\u63a5\\u53e3\\u8054\\u8c03\\u80fd\\u529b\\u3002"), 5.28, 4.9, 6.75, 1.22, size=15, color=PALETTE["ink"])

out = Path("docs") / "mall-project-report-cn-beautiful.pptx"
prs.save(out)
print(out)
