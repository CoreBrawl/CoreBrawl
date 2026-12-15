-- Import the generated artwork into editable Aseprite frames and tags.
local source = assert(app.open(app.params.input))
assert(source.width == 1536 and source.height == 1024)
local raw = Image(source.width,source.height,ColorMode.RGB)
raw:drawSprite(source,1)
local sprite = Sprite(320,320,ColorMode.RGB)
sprite.layers[1].name = "Sprite_Vesper"
local centers = {
  138, 393, 647, 899, 1143, 1411,
  133, 391, 647, 898, 1158, 1412,
  128, 381, 631, 889, 1145, 1391,
  128, 378, 620, 877, 1147, 1396
}
local times = {
  .14,.14,.14,.14,.12,.12, .063,.063,.063,.063,.063,.063,
  .035,.05,.05,.04,.045,.06, .035,.045,.055,.10,.10,.12
}
local lastRow = {0,256,490,785,1024,1280,1536}
for i=1,24 do
  if i>1 then sprite:newEmptyFrame() end
  local col,row = (i-1)%6,math.floor((i-1)/6)
  local left,right = col*256,(col+1)*256
  if row==3 then left,right=lastRow[col+1],lastRow[col+2] end
  local top,bottom = row*256,0
  for y=top,top+255 do
    for x=left,right-1 do
      if app.pixelColor.rgbaA(raw:getPixel(x,y))>120 then bottom=math.max(bottom,y) end
    end
  end
  assert(bottom>top, "Empty generated pose "..i)
  local dx,dy = 160-centers[i],288-bottom
  if i==5 or i==6 or i==10 then dy=dy-10 end
  local frame = Image(320,320,ColorMode.RGB)
  for y=top,top+255 do
    for x=left,right-1 do
      local c = raw:getPixel(x,y)
      local a = app.pixelColor.rgbaA(c)
      if a>55 and x+dx>=0 and x+dx<320 and y+dy>=0 and y+dy<320 then
        local alpha = math.min(255,math.floor((a-55)*255/185))
        frame:drawPixel(x+dx,y+dy,app.pixelColor.rgba(app.pixelColor.rgbaR(c),app.pixelColor.rgbaG(c),app.pixelColor.rgbaB(c),alpha))
      end
    end
  end
  sprite:newCel(sprite.layers[1],i,frame,Point(0,0))
  sprite.frames[i].duration=times[i]
end
for _,tag in ipairs({{"Idle",1,4},{"Jump",5,5},{"Fall",6,6},{"Run",7,12},{"Slash",13,18},{"DashSlash",19,22},{"Hurt",23,24}}) do
  sprite:newTag(tag[2],tag[3]).name=tag[1]
end
sprite:saveAs(app.params.output)
