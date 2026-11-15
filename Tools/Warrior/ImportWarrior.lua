-- Run with Aseprite --batch --script-param input=... --script-param output=... --script ImportWarrior.lua
local source = app.open(app.params.input)
local raw = Image(source.width, source.height, ColorMode.RGB)
raw:drawSprite(source, 1)
assert(source.width == 1536 and source.height == 1024, 'Expected a 6 x 4 sheet of 256px cells')
local sprite = Sprite(160, 160, ColorMode.RGB)
sprite.layers[1].name = 'Sprite_Warrior'
local centers = {135,135,135,135,135,135, 150,150,150,150,150,150, 125,132,120,100,110,126, 132,145,110,118,130,122}
local durations = {.18,.18,.18,.18,.1,.1, .08,.08,.08,.08,.08,.08, .06,.09,.09,.05,.08,.13, .12,.08,.10,.20, .10,.12}
for index = 1,24 do
  if index > 1 then sprite:newEmptyFrame() end
  local ox, oy = ((index-1)%6)*256, math.floor((index-1)/6)*256
  local bottom = 0
  -- Ground alignment uses opaque pixels only, ignoring the generated near-transparent background.
  for y=0,255 do for x=0,255 do
    if app.pixelColor.rgbaA(raw:getPixel(ox+x,oy+y)) > 200 then bottom=math.max(bottom,y) end
  end end
  local frame = Image(160,160,ColorMode.RGB)
  local dx,dy = 80-math.floor(centers[index]/2), 144-math.floor(bottom/2)
  if index==5 or index==6 then dy=dy-8 end
  for y=0,127 do for x=0,127 do
    local color=raw:getPixel(ox+x*2,oy+y*2)
    local alpha=app.pixelColor.rgbaA(color)
    local neighboringTrail = (index==17 and x<18) or (index==22 and x<8)
    if alpha > 90 and not neighboringTrail and x+dx>=0 and x+dx<160 and y+dy>=0 and y+dy<160 then
      frame:drawPixel(x+dx,y+dy,app.pixelColor.rgba(app.pixelColor.rgbaR(color),app.pixelColor.rgbaG(color),app.pixelColor.rgbaB(color),255))
    end
  end end
  sprite:newCel(sprite.layers[1], index, frame, Point(0,0))
  sprite.frames[index].duration=durations[index]
end
for _,tag in ipairs({{'Idle',1,4},{'Jump',5,5},{'Fall',6,6},{'Run',7,12},{'Slash',13,18},{'DashSlash',19,22},{'Hurt',23,24}}) do
  sprite:newTag(tag[2],tag[3]).name=tag[1]
end
sprite:saveAs(app.params.output)
print('Saved Warrior: '..#sprite.frames..' frames, '..#sprite.tags..' tags, 160 x 160')
