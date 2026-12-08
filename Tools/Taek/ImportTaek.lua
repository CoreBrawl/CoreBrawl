local pc = app.pixelColor
local function loadImage(path)
  local source = assert(app.open(path), path)
  local image = Image(source.width, source.height, ColorMode.RGB)
  image:drawSprite(source, 1)
  return image
end

-- Use the generated dye only inside the original artwork, preserving its alpha and registration.
local function transferDye(base, revision)
  assert(base.width == revision.width and base.height == revision.height, "Color edit must match the original canvas")
  for y = 0, base.height-1 do
    for x = 0, base.width-1 do
      local original = base:getPixel(x,y)
      local r, g, b, a = pc.rgbaR(original), pc.rgbaG(original), pc.rgbaB(original), pc.rgbaA(original)
      if a > 0 and r >= g+12 and g >= b+5 then
        local edited = revision:getPixel(x,y)
        local nr, ng, nb = pc.rgbaR(edited), pc.rgbaG(edited), pc.rgbaB(edited)
        if pc.rgbaA(edited) > 48 and nb > nr+12 and nb > ng+12 then
          base:drawPixel(x,y,pc.rgba(nr,ng,nb,a))
        elseif r >= 84 and g <= r*.59 and b <= r*.43 then
          -- Keep small saturated fringes from carrying the previous dye.
          base:drawPixel(x,y,pc.rgba(math.floor(r*.28),math.floor(r*.44),math.floor(r*.81),a))
        end
      end
    end
  end
end

local raw = loadImage(app.params.sheet)
transferDye(raw, loadImage(app.params.sheetDye))
assert(raw.width == 1536 and raw.height == 1024, "Expected the 4 by 4 pose sheet")
local size = 384
local sprite = Sprite(size, size, ColorMode.RGB)
sprite.layers[1].name = "Sprite_Taek"
-- Anchor each cel on the fighter's hips and feet, independently of the staff.
local hips = {183,153,173,151,166,153,170,158,159,163,149,173,126,130,159,135}
local feet = {247,246,238,237,234,243,241,242,239,239,239,240,239,239,238,237}
local durations = {.22,.24,.09,.09,.14,.12,.12,.14,.14,.12,.19,.12,.22,.14,.39,.20}
for i = 1, #hips do
  if i > 1 then sprite:newEmptyFrame() end
  local image = Image(size, size, ColorMode.RGB)
  local col, row = (i-1)%4, math.floor((i-1)/4)
  local baseline = i == 5 and 321 or 345
  for y = 0, 255 do
    for x = 0, 383 do
      local c = raw:getPixel(col*384+x, row*256+y)
      local a = pc.rgbaA(c)
      if a > 48 then
        local px, py = x-hips[i]+184, y-feet[i]+baseline
        assert(px >= 1 and px < size-1 and py >= 1 and py < size-1, "Pose crosses its frame bounds: "..i)
        image:drawPixel(px, py, pc.rgba(pc.rgbaR(c), pc.rgbaG(c), pc.rgbaB(c), math.min(255, math.floor((a-48)*255/199))))
      end
    end
  end
  sprite:newCel(sprite.layers[1], i, image, Point(0,0))
  sprite.frames[i].duration = durations[i]
end
local tags = {
  {"Idle",1,2},{"Run",3,4},{"Jump",5,5},{"Fall",6,6},
  {"Hurt",7,8},{"Slash",9,12},{"DashSlash",13,16}
}
for _, tag in ipairs(tags) do
  sprite:newTag(tag[2], tag[3]).name = tag[1]
end
sprite:saveAs("Assets/Art/Taek/Sprite_Taek.aseprite")

local function place(canvas, source, sx, sy, sw, sh, dx, dy, dw, dh, opacity)
  local layer = Image(dw, dh, ColorMode.RGB)
  for y = 0, dh-1 do
    for x = 0, dw-1 do
      local c = source:getPixel(sx+math.floor(x*sw/dw), sy+math.floor(y*sh/dh))
      layer:drawPixel(x, y, c)
    end
  end
  canvas:drawImage(layer, Point(dx,dy), opacity or 255, BlendMode.NORMAL)
end

local function save(image, destination)
  local output = Sprite(image.width, image.height, ColorMode.RGB)
  output:newCel(output.layers[1], 1, image, Point(0,0))
  output:saveAs(destination)
end

local poster = loadImage(app.params.poster)
transferDye(poster, loadImage(app.params.posterDye))
local name = loadImage(app.params.name)
local selectRoot = "Assets/Resources/CharacterSelect/"
local paper = loadImage(selectRoot.."Image_LobbyBackground.png")
local accent = loadImage(selectRoot.."Image_OrangeInkAccent.png")
local hudBase = loadImage("Assets/Resources/BattleHud/Image_KainHud.png")

-- Reuse the printed brush and plate texture in Taek's own blue palette.
local function dyeOrange(image, top, bottom)
  for y = top, bottom do
    for x = 0, image.width-1 do
      local c = image:getPixel(x,y)
      local r, g, b, a = pc.rgbaR(c), pc.rgbaG(c), pc.rgbaB(c), pc.rgbaA(c)
      if a > 0 and r-g >= 39 and r-b >= 68 then
        local strength = r/255
        image:drawPixel(x,y,pc.rgba(math.floor(75*strength), math.floor(125*strength), math.floor(220*strength), a))
      end
    end
  end
end

dyeOrange(accent, 0, accent.height-1)
dyeOrange(hudBase, 459, 499)

local illustration = Image(1160,580,ColorMode.RGB)
place(illustration,paper,255,70,1160,580,0,0,1160,580)
place(illustration,accent,0,0,accent.width,accent.height,-82,-15,920,640,219)
place(illustration,poster,0,0,poster.width,poster.height,30,-45,697,870)
save(illustration,selectRoot.."Image_TaekIllustration.png")

local portrait = Image(512,512,ColorMode.RGB)
place(portrait,paper,300,235,512,512,0,0,512,512)
place(portrait,accent,0,0,accent.width,accent.height,-119,-7,688,560,185)
place(portrait,poster,320,64,577,577,0,0,512,512)
save(portrait,selectRoot.."Image_TaekPortrait.png")

local nameplate = Image(768,256,ColorMode.RGB)
place(nameplate,name,0,0,name.width,name.height,0,0,768,256)
save(nameplate,selectRoot.."Image_TaekName.png")

local hud = Image(1086,362,ColorMode.RGB)
place(hud,hudBase,660,0,1512,724,187,0,899,362)
place(hud,poster,276,51,621,690,1,0,324,358)
save(hud,"Assets/Resources/BattleHud/Image_TaekHud.png")
