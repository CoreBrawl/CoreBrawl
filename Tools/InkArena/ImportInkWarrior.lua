-- Aseprite batch import. Separate source/export from the preserved pixel warrior.
local source=app.open(app.params.input)
assert(source.width==1536 and source.height==1024)
local raw=Image(source.width,source.height,ColorMode.RGB)
raw:drawSprite(source,1)
local sprite=Sprite(320,320,ColorMode.RGB)
sprite.layers[1].name='Sprite_InkWarrior'
local centers={138,138,138,138,135,144, 139,141,147,146,147,148, 128,135,120,114,124,130, 132,145,118,126,135,134}
local times={.18,.18,.18,.18,.1,.1, .08,.08,.08,.08,.08,.08, .06,.09,.09,.05,.08,.13, .12,.08,.10,.20,.10,.12}
for i=1,24 do
  if i>1 then sprite:newEmptyFrame() end
  local ox,oy=((i-1)%6)*256,math.floor((i-1)/6)*256
  local bottom=0
  for y=0,255 do for x=0,255 do
    if app.pixelColor.rgbaA(raw:getPixel(ox+x,oy+y))>200 then bottom=math.max(bottom,y) end
  end end
  local frame=Image(320,320,ColorMode.RGB)
  local dx,dy=160-centers[i],288-bottom
  if i==5 or i==6 then dy=dy-12 end
  for y=0,255 do for x=0,255 do
    local c=raw:getPixel(ox+x,oy+y)
    if app.pixelColor.rgbaA(c)>90 and x+dx>=0 and x+dx<320 and y+dy>=0 and y+dy<320 then
      frame:drawPixel(x+dx,y+dy,app.pixelColor.rgba(app.pixelColor.rgbaR(c),app.pixelColor.rgbaG(c),app.pixelColor.rgbaB(c),255))
    end
  end end
  sprite:newCel(sprite.layers[1],i,frame,Point(0,0))
  sprite.frames[i].duration=times[i]
end
for _,tag in ipairs({{'Idle',1,4},{'Jump',5,5},{'Fall',6,6},{'Run',7,12},{'Slash',13,18},{'DashSlash',19,22},{'Hurt',23,24}}) do
  sprite:newTag(tag[2],tag[3]).name=tag[1]
end
sprite:saveAs(app.params.output)
