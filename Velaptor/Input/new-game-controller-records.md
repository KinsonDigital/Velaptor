# [Game Controller DB](https://github.com/mdqinc/SDL_GameControllerDB) for SDL


## Windows

### Microsoft Xbox One Elite 2

- [x] Wired | DB RECORD NOT NEEDED
    - 0300938d5e040000ff02000000007200,Microsoft Xbox One Elite 2

- [x] Wireless (BTLE) | DB RECORD NOT NEEDED
    - 030000455e040000220b000023057200,Microsoft Xbox One Elite 2


### PS5 DualSense

- [x] Wired | DB RECORD NOTE NEEDED
    - 030057564c050000e60c000000016800,PS5 DualSense Controller

- ❌ Wireless (BT) | good god fuck windows.  I could not get it to connect. I give up.
    - 030057564c050000e60c000000006800,PS5 DualSense Controller


### 8BitDo Ultimate 2C

- [X] Wired | DB RECORD NOT NEEDED
    - 0300F57BC82D00000A31000000007200,8BitDo Ultimate 2C

- [ ] Wireless (BT) | DB_STATUS_HERE | No rumble feature and triggers do not ramp, they go straight to 100%
    - 030027fac82d00001b30000000000000,8BitDo Ultimate 2C

- [x] Wireless (2.4g) | DB RECORD NOT NEEDED
    - 0300f57bc82d00000a31000000007200,8BitDo Ultimate 2C


### 8BitDo SN30 Pro

- [x] Wired | DB RECORD NOT NEEDED | Triggers do not ramp. Windows issue and cannot be fixed.
    - 030005f0c82d00000121000000000000,8BitDo Xbox One SN30 Pro,

- [x] Wireless (BT) | DB RECORD NOT NEEDED | Triggers do not ramp. Windows issue and cannot be fixed.
    - 030005f0c82d00000121000000000000,8BitDo Xbox One SN30 Pro


### 8BitDo Zero 2

The 8BitDo Zero 2 controllers have the following input protocol modes:
1. switch => Y + Start | Nintendo Switch input | GREEN LED
2. dinput => B + Start | Microsoft/Windows Direct Input
3. xinput => X + Start | XBox 360 controller input
4. Keyboard => R + Start | Acts as a keyboard

- [x] Wired | DB RECORD NOT NEEDED
    - 0300846bc82f00001890000000000000,8BitDo Zero 2

- [x] Wireless (BT) | ADDED TO DB | xinput mode (X + Start)
    - 030044f05e040000e002000000007200,8BitDo Zero 2 (xinput mode),x:b2,a:b0,b:b1,y:b3,dpup:-a1,dpright:+a0,dpdown:+a1,dpleft:-a0,leftshoulder:b4,rightshoulder:b5,back:b6,start:b7,platform:Windows,

- [x] Wireless (BT) | ADDED TO DB | dinput mode (B + Start)
    - 03009761c82d00003032000000000000,8BitDo Zero 2,x:b4,a:b1,b:b0,y:b3,dpup:-a1,dpright:+a0,dpdown:+a1,dpleft:-a0,leftshoulder:b6,rightshoulder:b7,back:b10,start:b11,platform:Windows,

- [x] Wireless (BT) | ADDED TO DB | switch mode (Y + Start)
    - 0300b7e67e0500000920000000006803,8BitDo Zero 2 (switch mode),x:b3,a:b1,b:b0,y:b2,dpup:-a1,dpright:+a0,dpdown:+a1,dpleft:-a0,leftshoulder:b9,rightshoulder:b10,back:b4,start:b6,platform:Windows,


### GameSir G7 SE

- [x] Wired | DB RECORD NOT NEEDED
    - 0300938d5e040000ff02000000007200,GameSir G7 SE,




## Mac OS X

### Microsoft Xbox One Elite 2

- [ ] Wired | DB_STATUS_HERE
    - 030010f85e040000000b000017050000,Microsoft Xbox One Elite 2

- [ ] Wireless (BTLE) | DB_STATUS_HERE
    - 030018dc5e040000220b000000006800,Microsoft Xbox One Elite 2


### PS5 DualSense

- [ ] Wired | DB_STATUS_HERE
    - 030057564c050000e60c000000016800,PS5 DualSense Controller

- [ ] Wireless (BT) | DB_STATUS_HERE
    - 030057564c050000e60c000000006800,PS5 DualSense Controller


### 8BitDo Ultimate 2C

- [ ] Wired | DB_STATUS_HERE
    - 0300604ec82d00000a31000014010000,8BitDo Ultimate 2C

- [ ] Wireless (BT) | DB_STATUS_HERE | No rumble feature
    - 0500a769c82d00001b30000001000000,8BitDo Ultimate 2C

- [ ] Wireless (2.4g) | DB_STATUS_HERE
    - 0300604ec82d00000a31000014010000,8BitDo Ultimate 2C


### 8BitDo SN30 Pro

- [ ] Wired | DB_STATUS_HERE
    - 0300ce01c82d00000121000011010000,8BitDo SN30 Pro for Android,

- [ ] Wireless (BT) | DB_STATUS_HERE
    - 050005f0c82d00000121000000010000,8BitDo Xbox One SN30 Pro


### 8BitDo Zero 2

The 8BitDo Zero 2 controllers have the following input protocol modes:
1. switch => Y + Start | Nintendo Switch input | GREEN LED
2. dinput => B + Start | Microsoft/Windows Direct Input
3. xinput => X + Start | XBox 360 controller input
4. Keyboard => R + Start | Acts as a keyboard

- [ ] Wired | DB_STATUS_HERE
    - 03009e1dc82d00001890000011010000,8BitDo Zero 2

- [ ] Wireless (BT) | DB_STATUS_HERE | xinput mode (X + Start)
    - 0500846b5e040000e002000003090000,8BitDo Zero 2 (xinput mode)

- [ ] Wireless (BT) | DB_STATUS_HERE | dinput mode (B + Start)
    - 0500846bc82d00003032000000010000,8BitDo Zero 2 (dinput mode)

- [ ] Wireless (BT) | DB_STATUS_HERE | switch mode (Y + Start)
    - 0300d71f7e0500000920000000006803,8BitDo Zero 2 (switch mode)


### GameSir G7 SE

- [ ] Wired | DB_STATUS_HERE
    - 030029e0373500008210000010010000,GameSir G7 SE,




## Linux


### Microsoft Xbox One Elite 2

- [x] Wired | ADDED TO DB
030010f85e040000000b000017050000,Microsoft Xbox One Elite 2,a:b0,b:b1,back:b6,dpdown:h0.4,dpleft:h0.8,dpright:h0.2,dpup:h0.1,guide:b8,leftshoulder:b4,leftstick:b9,lefttrigger:a2,leftx:a0,lefty:a1,paddle1:b12,paddle2:b14,paddle3:b11,paddle4:b13,rightshoulder:b5,rightstick:b10,righttrigger:a5,rightx:a3,righty:a4,start:b7,x:b2,y:b3,crc:f810,platform:Linux,

- [x] Wireless (BTLE)-- | ADDED TO DB
030018dc5e040000220b000000006800,Microsoft Xbox One Elite 2,y:b3,b:b1,a:b0,x:b2,dpup:b11,dpright:b14,dpdown:b12,dpleft:b13,leftshoulder:b9,rightshoulder:b10,leftstick:b7,rightstick:b8,back:b4,guide:b5,start:b6,paddle1:b15,paddle2:b16,paddle3:b17,paddle4:b18,lefttrigger:a4,righttrigger:a5,leftx:a0,lefty:a1,rightx:a2,righty:a3,platform:Linux,


### PS5 DualSense

- [x] Wired | DB RECORD NOT NEEDED
030057564c050000e60c000000016800,PS5 DualSense Controller

- [x] Wireless (BT)-- | DB RECORD NOT NEEDED
030057564c050000e60c000000006800,PS5 DualSense Controller


### 8BitDo Ultimate 2C

- [x] Wired | DB RECORD NOT NEEDED
0300604ec82d00000a31000014010000,8BitDo Ultimate 2C

- [x] Wireless (BT)-- | DB RECORD NOT NEEDED | No rumble feature
0500a769c82d00001b30000001000000,8BitDo Ultimate 2C

- [x] Wireless (2.4g)-- | DB RECORD NOT NEEDED
0300604ec82d00000a31000014010000,8BitDo Ultimate 2C


### 8BitDo SN30 Pro

- [x] Wired | DB RECORD NOT NEEDED
0300ce01c82d00000121000011010000,8BitDo SN30 Pro for Android,

- [x] Wireless (BT)-- | DB RECORD NOT NEEDED
050005f0c82d00000121000000010000,8BitDo Xbox One SN30 Pro


### 8BitDo Zero 2

The 8BitDo Zero 2 controllers have the following input protocol modes:
1. switch -> Y + Start | Nintendo Switch input | GREEN LED
2. dinput -> B + Start | Microsoft/Windows Direct Input
3. xinput -> X + Start | XBox 360 controller input
4. Keyboard -> R + Start | Acts as a keyboard

- [x] Wired DB RECORD NOT NEEDED
03009e1dc82d00001890000011010000,8BitDo Zero 2,a:b1,b:b0,back:b10,dpdown:+a1,dpleft:-a0,dpright:+a0,dpup:-a1,leftshoulder:b6,rightshoulder:b7,start:b11,x:b4,y:b3,platform:Linux,

- [x] Wireless (BT)-- | ADDED TO DB | xinput mode (X + Start)
0500846b5e040000e002000003090000,8BitDo Zero 2 (xinput mode),a:b0,b:b1,x:b2,y:b3,back:b6,dpdown:+a1,dpleft:-a0,dpright:+a0,dpup:-a1,leftshoulder:b4,rightshoulder:b5,start:b7,platform:Linux,

- [x] Wireless (BT)-- | ADDED TO DB | dinput mode (B + Start)
0500846bc82d00003032000000010000,8BitDo Zero 2 (dinput mode),a:b1,b:b0,x:b4,y:b3,back:b10,dpdown:+a1,dpleft:-a0,dpright:+a0,dpup:-a1,leftshoulder:b6,rightshoulder:b7,start:b11,platform:Linux,

- [x] Wireless (BT)-- | ADDED TO DB | switch mode (Y + Start)
0300d71f7e0500000920000000006803,8BitDo Zero 2 (switch mode),x:b3,a:b1,b:b0,y:b2,dpup:-a1,dpright:+a0,dpdown:+a1,dpleft:-a0,leftshoulder:b9,rightshoulder:b10,back:b4,start:b6,platform:Linux,


### GameSir G7 SE

- [x] Wired | DB RECORD NOT NEEDED
030029e0373500008210000010010000,GameSir G7 SE,a:b0,b:b1,x:b3,y:b4,back:b10,guide:b12,start:b11,leftshoulder:b6,rightshoulder:b7,leftstick:b13,rightstick:b14,leftx:a0,lefty:a1,rightx:a2,righty:a3,lefttrigger:a5,righttrigger:a4,dpup:h0.1,dpdown:h0.4,dpleft:h0.8,dpright:h0.2,platform:Linux,




## Android

### Microsoft Xbox One Elite 2

- [ ] Wired | DB_STATUS_HERE
    - 030010f85e040000000b000017050000,Microsoft Xbox One Elite 2

- [ ] Wireless (BTLE) | DB_STATUS_HERE
    - 030018dc5e040000220b000000006800,Microsoft Xbox One Elite 2


### PS5 DualSense

- [ ] Wired | DB_STATUS_HERE
    - 030057564c050000e60c000000016800,PS5 DualSense Controller

- [ ] Wireless (BT) | DB_STATUS_HERE
    - 030057564c050000e60c000000006800,PS5 DualSense Controller


### 8BitDo Ultimate 2C

- [ ] Wired | DB_STATUS_HERE
    - 0300604ec82d00000a31000014010000,8BitDo Ultimate 2C

- [ ] Wireless (BT) | DB_STATUS_HERE | No rumble feature
    - 0500a769c82d00001b30000001000000,8BitDo Ultimate 2C

- [ ] Wireless (2.4g) | DB_STATUS_HERE
    - 0300604ec82d00000a31000014010000,8BitDo Ultimate 2C


### 8BitDo SN30 Pro

- [ ] Wired | DB_STATUS_HERE
    - 0300ce01c82d00000121000011010000,8BitDo SN30 Pro for Android,

- [ ] Wireless (BT) | DB_STATUS_HERE
    - 050005f0c82d00000121000000010000,8BitDo Xbox One SN30 Pro


### 8BitDo Zero 2

The 8BitDo Zero 2 controllers have the following input protocol modes:
1. switch => Y + Start | Nintendo Switch input | GREEN LED
2. dinput => B + Start | Microsoft/Windows Direct Input
3. xinput => X + Start | XBox 360 controller input
4. Keyboard => R + Start | Acts as a keyboard

- [ ] Wired | DB_STATUS_HERE
    - 03009e1dc82d00001890000011010000,8BitDo Zero 2

- [ ] Wireless (BT) | DB_STATUS_HERE | xinput mode (X + Start)
    - 0500846b5e040000e002000003090000,8BitDo Zero 2 (xinput mode)

- [ ] Wireless (BT) | DB_STATUS_HERE | dinput mode (B + Start)
    - 0500846bc82d00003032000000010000,8BitDo Zero 2 (dinput mode)

- [ ] Wireless (BT) | DB_STATUS_HERE | switch mode (Y + Start)
    - 0300d71f7e0500000920000000006803,8BitDo Zero 2 (switch mode)


### GameSir G7 SE

- [ ] Wired | DB_STATUS_HERE
    - 030029e0373500008210000010010000,GameSir G7 SE,




## iOS

### Microsoft Xbox One Elite 2

- [ ] Wired | DB_STATUS_HERE
    - 030010f85e040000000b000017050000,Microsoft Xbox One Elite 2

- [ ] Wireless (BTLE) | DB_STATUS_HERE
    - 030018dc5e040000220b000000006800,Microsoft Xbox One Elite 2


### PS5 DualSense

- [ ] Wired | DB_STATUS_HERE
    - 030057564c050000e60c000000016800,PS5 DualSense Controller

- [ ] Wireless (BT) | DB_STATUS_HERE
    - 030057564c050000e60c000000006800,PS5 DualSense Controller


### 8BitDo Ultimate 2C

- [ ] Wired | DB_STATUS_HERE
    - 0300604ec82d00000a31000014010000,8BitDo Ultimate 2C

- [ ] Wireless (BT) | DB_STATUS_HERE | No rumble feature
    - 0500a769c82d00001b30000001000000,8BitDo Ultimate 2C

- [ ] Wireless (2.4g) | DB_STATUS_HERE
    - 0300604ec82d00000a31000014010000,8BitDo Ultimate 2C


### 8BitDo SN30 Pro

- [ ] Wired | DB_STATUS_HERE
    - 0300ce01c82d00000121000011010000,8BitDo SN30 Pro for Android,

- [ ] Wireless (BT) | DB_STATUS_HERE
    - 050005f0c82d00000121000000010000,8BitDo Xbox One SN30 Pro


### 8BitDo Zero 2

The 8BitDo Zero 2 controllers have the following input protocol modes:
1. switch => Y + Start | Nintendo Switch input | GREEN LED
2. dinput => B + Start | Microsoft/Windows Direct Input
3. xinput => X + Start | XBox 360 controller input
4. Keyboard => R + Start | Acts as a keyboard

- [ ] Wired | DB_STATUS_HERE
    - 03009e1dc82d00001890000011010000,8BitDo Zero 2

- [ ] Wireless (BT) | DB_STATUS_HERE | xinput mode (X + Start)
    - 0500846b5e040000e002000003090000,8BitDo Zero 2 (xinput mode)

- [ ] Wireless (BT) | DB_STATUS_HERE | dinput mode (B + Start)
    - 0500846bc82d00003032000000010000,8BitDo Zero 2 (dinput mode)

- [ ] Wireless (BT) | DB_STATUS_HERE | switch mode (Y + Start)
    - 0300d71f7e0500000920000000006803,8BitDo Zero 2 (switch mode)


### GameSir G7 SE

- [ ] Wired | DB_STATUS_HERE
    - 030029e0373500008210000010010000,GameSir G7 SE,
