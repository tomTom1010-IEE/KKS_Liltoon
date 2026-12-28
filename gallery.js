"use strict";

const {rows, version} = window.lilToonData;
const el = id => document.getElementById(id);
const key = r => [r.group, r.shader, r.case].join("/");
const names = [...new Set(rows.map(r => r.shader))].sort();
const paired = rows.filter(r => r.kind === "paired").length;
const shader = el("shader"), group = el("group"), frame = el("frame"), sort = el("sort");
const groups = {
  series: ["All variants", "全系列"],
  effects: ["Shading & skin", "着色与皮肤"],
  passes: ["Passes & depth", "多通道与深度"],
  normals: ["Normals", "法线"],
  layers: ["Layers & reflections", "图层与反射"],
  mixed: ["Texture sizes", "混合尺寸"],
  queues: ["Hair stencil", "前发模板"],
  light: ["Lighting & fog", "光照与雾"],
  probes: ["Reflection probes", "盒投影与双探针"]
};
const descriptions = {
  series: ["The same main texture is used with each material preset. Combined tests enable only features present in that variant.", "以相同主贴图和模板初值渲染；综合效果只对该变体具有的属性赋值。"],
  effects: ["Procedural images isolate shading effects. Skin and overlay tests use region masks.", "单项着色与组合效果使用程序生成的输入图案。皮肤和覆盖层使用区域遮罩。"],
  passes: ["These tests use occluders, depth probes, low-poly spheres, shadow casters or a refraction background.", "按测试分别使用遮挡面、深度探针、低模细分球、投影物或折射背景。"],
  normals: ["The same input is encoded as RG or AG. Missing textures use the engine’s neutral normal.", "同一输入信号分别编码为 RG 或 AG。缺图时使用引擎内置的中性法线。"],
  layers: ["Individual tests isolate layers, masks, anisotropy, SDF shadows, transparency and reflections.", "按用例分别激活图层、遮罩、各向异性、SDF、透明或反射效果。"],
  mixed: ["Rectangular and non-power-of-two textures, linear and sRGB inputs, different mip chains, texture swaps and resets.", "包含矩形、非二次幂、不同 mip 和线性或 sRGB 贴图，覆盖换图与清空。"],
  queues: ["Inside each image, only the left half receives stencil Ref 2. The q and eyes values are the front hair and eye render queues.", "每张图左半侧模拟写入 Ref 2，右半侧为对照。q 表示前发队列，eyes 表示眼材质队列。"],
  light: ["Tests cover the main light, six point lights, spot light, ambient light and fog. The number after pixel is the Pixel Light Count.", "主光、六盏点光、聚光、环境光与雾分别测试。pixel 后的数值是 Pixel Light Count。"],
  probes: ["A six-face checker cubemap and a second environment test box projection, blending, priority and manual overrides. Each probe change settles for two frames.", "六面棋盘图与另一张环境图。单探针、盒投影、等权混合、Simple 与手动覆盖分别测试；改变探针后等待两帧。"]
};
const zh = {
  default:"默认材质", features:"综合效果", noReceive:"不接收投影", receive:"接收投影", detail:"DetailMask 反向 G", inverseGreen:"独立反向 G", face:"面部明暗图", tile:"法线平铺", specularTile:"高光与平铺法线", depth:"遮挡", depthOnly:"仅深度", ag:"法线 AG", rg:"法线 RG", ambient:"环境光同值", ambientLinear:"环境光等效输入", beforeAO:"未加 AO", alphaReplace:"替换 Alpha", alphaMultiply:"乘算 Alpha", sdfLut:"SDF 与 LUT", dissolve:"溶解", fourFour:"4 重复 + 4 钳制", sevenRepeat:"7 重复 + 1 钳制", probe:"场景探针", overrideProbe:"手动覆盖探针", shade:"阴影", normal:"法线", reflection:"反射", specular:"高光", rim:"边缘光", original:"原始状态", emptyLayers:"空图层", aniso:"各向异性", anisoSmooth:"平滑各向异性", third:"第三层主贴图", point:"点光", vertex:"顶点光", high:"高细分", low:"低", fogLinear:"线性雾", fogExponential:"指数雾", fogExponentialSquared:"指数平方雾"
};
const probeNames = {manual:"指定 Cubemap", empty:"无场景探针", single:"单探针", box:"盒投影", flat:"关闭盒投影", blend:"双探针等权混合", onlyHot:"仅第二个探针", again:"恢复双探针", simple:"Simple 高优先级探针", override:"覆盖两个探针"};
const english = {features:"Combined effects", default:"Default material", sdfLut:"SDF + LUT", sdf:"SDF", pom:"POM", ag:"AG", rg:"RG", matcap:"MatCap", hdr:"HDR", fourFour:"4 repeat + 4 clamp", sevenRepeat:"7 repeat + 1 clamp", aniso:"Anisotropy", eye35:"35% opacity", eye1:"Opaque", eye0:"Zero opacity", ambientLinear:"Matched ambient", box:"Box projection"};
const text = (en, cn) => chinese ? cn : en;

function caseName(r) {
  if (chinese) return (r.group === "probes" ? probeNames : zh)[r.case] || r.case;
  if (r.group === "queues") return r.case;
  return english[r.case] || (r.case.charAt(0).toUpperCase() + r.case.slice(1)).replace(/([a-z])([A-Z0-9])/g, (_,a,b) => a+" "+b.toLowerCase());
}
function noteFor(r) {
  if (r.kind === "fog") return text("Known difference: the KKS release omits these fog variants. KK retains scene fog. This pair is excluded from matched-condition statistics.", "已知差异：KKS 发布包没有保留对应雾变体，KK 版保留场景雾。该组不计入同条件误差。");
  if (r.kind === "ambient") return text("Known difference: the engines convert identical ambientLight values differently. See ambientLinear for equivalent inputs.", "已知差异：两个版本的 RenderSettings.ambientLight 对同一数值的颜色空间处理不同。等效输入见 ambientLinear。");
  if (r.case === "ambientLinear") return text("The two engines receive equivalent linear ambient light. This is a matched-condition pair.", "两边传入等效线性环境光；该组计入同条件误差。");
  if (r.shader.endsWith("LiquidOverlay") && r.case === "default") return text("The overlay leaves the background untouched until liquid parameters are active.", "液体参数未激活时不应覆盖背景。");
  if (r.case.startsWith("aniso")) return text("Local highlight edges can differ, particularly with a hard threshold. NoMask omits the anisotropy strength mask.", "局部高光边界差异较明显，尤其是硬阈值模式。NoMask 表示未绑定各向异性强度图。");
  if (r.case === "probeBox") return text("An immediate readback of this simple environment showed no change. See Reflection probes for the off-center tests.", "简单环境图切换后立即读回，两端都没有可见差值。偏心探针的结果见“盒投影与双探针”组。");
  if (r.group === "passes" && r.shader.endsWith("LiquidOverlay")) return text("At queue 3050 the overlay did not receive the main light’s screen-space shadow. Queue 2480 is a diagnostic control.", "默认队列 3050 未接收屏幕空间主光投影；queue2480 是临时降低队列的对照。");
  return text(...descriptions[r.group]);
}
function options(node, items, value) {
  node.replaceChildren(...items.map(([v, t]) => new Option(t, v)));
  node.value = items.some(([v]) => v === value) ? value : items[0][0];
}
function label(node, value) {
  node.title = value;
  node.setAttribute("aria-label", value);
}
let chinese = navigator.language.toLowerCase().startsWith("zh");
try {
  const pref = new URLSearchParams(location.search).get("lang") || localStorage.getItem("lilToonLang");
  if (pref === "en" || pref === "zh") chinese = pref === "zh";
} catch {}
let subset = [], pos = 0, generation = 0, messageTimer;

// A pair is only revealed when both images belong to the current selection.
async function renderPair(r) {
  const active = ++generation;
  el("pair").setAttribute("aria-busy", "true");
  el("failed").hidden = true;
  try {
    await Promise.all(["kk", "kks"].map(tag => {
      const image = el(tag);
      const url = "frames/" + r[tag] + ".png";
      image.alt = tag.toUpperCase() + " / " + key(r);
      if (image.getAttribute("src") !== url || (image.complete && !image.naturalWidth)) image.src = url;
      return image.decode();
    }));
    if (generation === active) el("pair").setAttribute("aria-busy", "false");
  } catch {
    if (generation !== active) return;
    el("failed").textContent = text("The image pair could not load. Check your connection and reload.", "这组图片未能加载，请检查网络后刷新。");
    el("failed").hidden = false;
  }
}
function draw(index) {
  pos = (index + subset.length) % subset.length;
  const r = subset[pos];
  frame.value = key(r);
  frame.title = frame.selectedOptions[0].text;
  shader.title = shader.selectedOptions[0].text;
  el("feedback").hidden = true;
  el("at").textContent = (pos + 1) + " / " + subset.length;
  el("prev").disabled = el("next").disabled = subset.length < 2;
  el("title").textContent = r.shader + " / " + r.case;
  renderPair(r);
  for (const tag of ["mae","rmse"]) el(tag).textContent = r[tag].toFixed(4);
  el("peak").textContent = r.peak;
  el("pct").textContent = r.over32pct.toFixed(3) + "%";
  el("note").textContent = noteFor(r);
  el("note").className = r.kind === "paired" ? "" : "special";
  if (location.hash.slice(1) !== key(r)) history.replaceState(null, "", "#" + key(r));
}
function fill(target) {
  const allowed = rows.filter(r => !shader.value || r.shader === shader.value);
  const available = Object.entries(groups).filter(([g]) => allowed.some(r => r.group === g));
  options(group, [["", text("All tests", "全部测试")], ...available.map(([g, label]) => [g, text(...label)])], group.value);
  subset = allowed.filter(r => !group.value || group.value === r.group);
  if (sort.value === "error") subset.sort((a,b) => b.mae - a.mae);
  if (sort.value === "peaks") subset.sort((a,b) => b.over32pct - a.over32pct || b.peak - a.peak);
  options(frame, subset.map(r => [key(r), caseName(r) + " · " + r.shader]), target);
  draw(frame.selectedIndex);
}
function updateLanguage(target) {
  document.documentElement.lang = text("en", "zh-CN");
  document.title = text("lilToon KK vs KKS | Render comparison", "lilToon KK | 渲染对照");
  for (const n of document.querySelectorAll("[data-en]")) n.textContent = text(n.dataset.en, n.dataset.zh);
  el("langtext").textContent = text("中文", "English");
  label(el("lang"), text("切换至中文", "Switch to English"));
  label(el("prev"), text("Previous pair", "上一组"));
  label(el("next"), text("Next pair", "下一组"));
  label(el("share"), text("Copy link to this pair", "复制本组链接"));
  label(el("filters"), text("Comparison filters", "对照筛选"));
  el("version").textContent = "KK " + version;
  el("summary").textContent = text(names.length + " variants · " + rows.length + " comparisons", names.length + " 个变体 · " + rows.length + " 组对照");
  el("subset").textContent = text(paired + " matched · " + (rows.length - paired) + " environment differences", paired + " 组同条件 · " + (rows.length - paired) + " 组环境差异");
  options(sort, [["source", text("Test order", "测试顺序")], ["error", text("Highest MAE", "平均差值从高到低")], ["peaks", text("Local differences", "局部差值从高到低")]], sort.value);
  options(shader, [["", text("All variants", "全部变体")], ...names.map(n => [n,n])], shader.value);
  fill(target);
}
for (const node of [shader, group, sort]) node.onchange = () => fill("");
frame.onchange = () => draw(frame.selectedIndex);
el("next").onclick = () => draw(pos + 1);
el("prev").onclick = () => draw(pos - 1);
el("lang").onclick = () => {
  chinese = !chinese;
  const lang = text("en","zh");
  try { localStorage.setItem("lilToonLang", lang); } catch {}
  history.replaceState(null, "", "?lang=" + lang + location.hash);
  updateLanguage(frame.value);
};
el("share").onclick = async () => {
  const msg = el("feedback"), url = location.href;
  clearTimeout(messageTimer);
  try {
    await navigator.clipboard.writeText(url);
    msg.textContent = text("Link copied", "链接已复制");
    messageTimer = setTimeout(() => { msg.hidden = true; }, 1800);
  } catch { msg.textContent = url; }
  msg.hidden = false;
};
document.addEventListener("keydown", e => {
  if (e.target.tagName === "SELECT" || e.ctrlKey || e.altKey || e.metaKey) return;
  if (e.key === "ArrowLeft" || e.key === "ArrowRight") {
    e.preventDefault();
    draw(pos + (e.key === "ArrowLeft" ? -1 : 1));
  }
});
window.addEventListener("hashchange", () => {
  shader.value = group.value = "";
  fill(location.hash.slice(1));
});
updateLanguage(location.hash.slice(1) || "series/lilToon/features");
