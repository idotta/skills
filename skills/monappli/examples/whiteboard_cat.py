import json, random, string, time
random.seed(7)
NOW = int(time.time() * 1000)
KEYS = [f"a{c}" for c in "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz"]
GROUP = "".join(random.choices(string.ascii_letters + string.digits, k=21))
els = []
def base(t, x, y, w, h, bg="transparent", sw=2, stroke="#1e1e1e", roundness=None):
    e = dict(id=f"cat{len(els):03d}" + "".join(random.choices(string.ascii_lowercase, k=12)), type=t, x=x, y=y,
             width=w, height=h, angle=0, strokeColor=stroke, backgroundColor=bg, fillStyle="solid",
             strokeWidth=sw, strokeStyle="solid", roughness=1, opacity=100, groupIds=[GROUP], frameId=None,
             index=KEYS[len(els)], roundness=roundness, seed=random.randint(1, 2**31 - 1), version=1,
             versionNonce=random.randint(1, 2**31 - 1), isDeleted=False, boundElements=None, updated=NOW,
             link=None, locked=False)
    els.append(e)
    return e
def ellipse(x, y, w, h, bg, sw=2):
    return base("ellipse", x, y, w, h, bg, sw)
def line(x, y, pts, bg="transparent", sw=2, stroke="#1e1e1e", curved=False):
    xs = [p[0] for p in pts]; ys = [p[1] for p in pts]
    e = base("line", x, y, max(xs) - min(xs), max(ys) - min(ys), bg, sw, stroke, {"type": 2} if curved else None)
    e.update(points=pts, lastCommittedPoint=None, startBinding=None, endBinding=None,
             startArrowhead=None, endArrowhead=None)
    return e
def text(x, y, s, size=36):
    e = base("text", x, y, size * 0.55 * len(s), size * 1.25)
    e.update(text=s, fontSize=size, fontFamily=5, textAlign="left", verticalAlign="top", containerId=None,
             originalText=s, autoResize=True, lineHeight=1.25)
    return e

ORANGE, DARK, PINK = "#ffc078", "#1e1e1e", "#ffc9c9"
line(500, 400, [[0, 0], [70, -10], [95, -80], [65, -140], [40, -150]], sw=10, stroke="#e8590c", curved=True)  # tail
ellipse(310, 270, 200, 190, ORANGE)                                   # body
ellipse(360, 320, 100, 110, "#fff4e6")                                 # belly
line(332, 95, [[0, 80], [18, 0], [70, 45], [0, 80]], ORANGE)           # left ear
line(418, 95, [[0, 45], [52, 0], [70, 80], [0, 45]], ORANGE)           # right ear
line(345, 118, [[0, 45], [10, 0], [38, 30], [0, 45]], PINK, sw=1)      # inner ears
line(437, 118, [[0, 30], [28, 0], [38, 45], [0, 30]], PINK, sw=1)
ellipse(320, 130, 180, 160, ORANGE)                                   # head
line(395, 138, [[0, 0], [5, 22]], sw=3, stroke="#e8590c")              # tabby stripes
line(410, 134, [[0, 0], [0, 26]], sw=3, stroke="#e8590c")
line(425, 138, [[0, 0], [-5, 22]], sw=3, stroke="#e8590c")
ellipse(358, 172, 38, 42, "#ffffff")                                  # eyes
ellipse(424, 172, 38, 42, "#ffffff")
ellipse(370, 180, 14, 28, DARK)                                       # pupils
ellipse(436, 180, 14, 28, DARK)
ellipse(373, 184, 5, 6, "#ffffff", sw=1)                              # eye shine
ellipse(439, 184, 5, 6, "#ffffff", sw=1)
line(400, 226, [[0, 0], [20, 0], [10, 12], [0, 0]], PINK)             # nose
line(392, 238, [[0, 0], [9, 9], [18, 0], [27, 9], [36, 0]], curved=True)  # mouth
for dy, ey in ((0, -10), (10, 0), (20, 12)):                          # whiskers
    line(368, 228 + dy, [[0, 0], [-62, ey]], sw=1)
    line(452, 228 + dy, [[0, 0], [62, ey]], sw=1)
ellipse(335, 440, 55, 32, ORANGE)                                     # paws
ellipse(430, 440, 55, 32, ORANGE)
line(350, 446, [[0, 0], [0, 12]], sw=1); line(365, 446, [[0, 0], [0, 12]], sw=1)
line(445, 446, [[0, 0], [0, 12]], sw=1); line(460, 446, [[0, 0], [0, 12]], sw=1)
text(540, 110, "Miau!")

print(json.dumps({"elements": [{"elementId": e["id"], "version": e["version"], "isDeleted": False, "data": e} for e in els]}))
