-- Import the generated sheet into editable, named Aseprite animation frames.
local source = assert(app.open(app.params.input))
assert(source.width == 1536 and source.height == 1024)
local raw = Image(source.width,source.height,ColorMode.RGB)
raw:drawSprite(source,1)
local sprite = Sprite(320,320,ColorMode.RGB)
sprite.layers[1].name = "Sprite_Orin"
local ranges = {
  {50,211,122},{308,468,379},{565,725,637},{823,978,894},{1051,1246,1157},{1311,1498,1411},
  {25,226,137},{287,492,393},{536,746,653},{792,997,912},{1049,1254,1169},{1311,1509,1429},
  {31,207,115},{261,474,369},{501,727,609},{742,1029,879},{1019,1287,1133},{1298,1510,1387},
  {16,223,118},{272,479,378},{517,728,619},{746,1022,868},{1053,1233,1134},{1297,1508,1413}
}
local times = {.14,.14,.14,.14,.12,.12, .068,.068,.068,.068,.068,.068,
               .045,.05,.055,.08,.07,.09, .07,.09,.085,.16,.10,.12}
local pixel = app.pixelColor
for index,range in ipairs(ranges) do
  if index>1 then sprite:newEmptyFrame() end
  local left,right,center = table.unpack(range)
  local top = math.floor((index-1)/6)*256
  local width = right-left+1
  local seen,best = {},{}
  -- Two staff tips overlap the column bounding boxes, so keep only the main connected pose.
  for y=0,255 do
    for x=0,width-1 do
      local start = y*width+x
      if not seen[start] and pixel.rgbaA(raw:getPixel(left+x,top+y))>74 then
        local stack={start}
        seen[start]=true
        local cursor=1
        while cursor<=#stack do
          local n=stack[cursor]
          cursor=cursor+1
          local px,py=n%width,math.floor(n/width)
          local function append(nx,ny)
            if nx<0 or nx>=width or ny<0 or ny>=256 then return end
            local key=ny*width+nx
            if seen[key] or pixel.rgbaA(raw:getPixel(left+nx,top+ny))<=74 then return end
            seen[key]=true
            stack[#stack+1]=key
          end
          append(px-1,py); append(px+1,py); append(px,py-1); append(px,py+1)
        end
        if #stack>#best then best=stack end
      end
    end
  end
  assert(#best>500,"Missing pose "..index)
  local bottom=0
  for _,n in ipairs(best) do
    local x,y=n%width,math.floor(n/width)
    if pixel.rgbaA(raw:getPixel(left+x,top+y))>130 then bottom=math.max(bottom,y) end
  end
  local frame=Image(320,320,ColorMode.RGB)
  local baseline=(index==5 or index==6 or index==9 or index==10) and 279 or 288
  for _,n in ipairs(best) do
    local x,y=n%width,math.floor(n/width)
    local tx,ty=x+left+160-center,y+baseline-bottom
    local c=raw:getPixel(left+x,top+y)
    if tx>=0 and tx<320 and ty>=0 and ty<320 then
      local alpha=math.min(255,math.floor((pixel.rgbaA(c)-62)*255/170))
      frame:drawPixel(tx,ty,pixel.rgba(pixel.rgbaR(c),pixel.rgbaG(c),pixel.rgbaB(c),alpha))
    end
  end
  sprite:newCel(sprite.layers[1],index,frame,Point(0,0))
  sprite.frames[index].duration=times[index]
end
for _,tag in ipairs({{"Idle",1,4},{"Jump",5,5},{"Fall",6,6},{"Run",7,12},{"Slash",13,18},{"DashSlash",19,22},{"Hurt",23,24}}) do
  sprite:newTag(tag[2],tag[3]).name=tag[1]
end
sprite:saveAs(app.params.output)
