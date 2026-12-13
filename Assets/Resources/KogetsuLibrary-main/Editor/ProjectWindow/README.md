# Project Window Enhancements (Unity 6.6+)

เปิดใช้อัตโนมัติหลัง Unity compile โดยมีเฉพาะ Editor code ใน assembly `KogetsuLibrary.Editor`.

ค่าเริ่มต้นคือแสดง `.นามสกุล` ตามหลังชื่อ เช่น `Player.cs`. เลือกกล่องสีได้ใน Settings.

## การใช้งาน

- `Tools > Kogetsu Library > Project Window > Git Status Icons`: เปิด/ปิดไอคอน Git
- `Tools > Kogetsu Library > Project Window > Settings...`: หน้าต่างตั้งค่าพร้อม preview
- `.extension (Default)`: ชื่อและนามสกุลจริง เช่น `Player.cs` (ค่าเริ่มต้น)
- `Colored badge`: ชื่อพร้อมกล่องสี เช่น `Player [cs]`
- `Tools > Kogetsu Library > Project Window > Show File Extensions`: เปิด/ปิดการแสดงนามสกุลทั้งสองโหมด
- `Tools > Kogetsu Library > Project Window > Refresh Git Status`: อ่านสถานะทันที
- ปรับค่าและดูข้อผิดพลาดได้ทั้งใน Settings และ `Edit > Preferences > Kogetsu Library > Project Window`
- ทั้งสองฟังก์ชันเปิดเป็นค่าเริ่มต้น และจำการตั้งค่าแยกตามโปรเจกต์/เครื่อง

## Git overlays

ต้องมี Git CLI ใน PATH และแพ็กเกจ `com.unity.collab-proxy` (Unity Version Control).
โหลด texture และคำนวณตำแหน่ง overlay ผ่าน helper ของแพ็กเกจต้นฉบับ โดยไม่คัดลอกภาพมาไว้ใน Resources.

| Git | ไอคอน Unity Version Control |
|---|---|
| Untracked (`??`) | Private |
| Ignored (`!!`) | Ignored |
| Staged add / copy | Added |
| Modified / type changed | Checked out / Changed |
| Renamed | Moved |
| Deleted | Deleted local |
| Merge conflict | Conflicted |
| โฟลเดอร์มีไฟล์เปลี่ยนแปลง | Changed (หรือ Conflicted) |
| Clean | ไม่มี overlay ตาม Unity Version Control |

รวมสถานะไฟล์ `.meta` เข้ากับ asset; tooltip แยก Index และ Working tree.
ไฟล์ที่ถูกลบจะไม่ปรากฏเป็นแถวใน Project window แต่สถานะสะท้อนไปที่โฟลเดอร์แม่.
Git ไม่มีสถานะ lock/out-of-date ที่ตรงกับ UVCS จึงไม่แสดงสถานะเหล่านั้นโดยคาดเดา.
ตรวจทุก 4 วินาที และเมื่อ project เปลี่ยนหรือ Unity กลับมาได้รับ focus. อ่านผ่าน
`git status --porcelain=v1 -z --ignored=matching --untracked-files=normal` แบบไม่มี optional locks;
ไม่มีคำสั่ง stage, commit, tag, checkout, fetch หรือ push.

## File extensions

แสดงชื่อไฟล์ตามด้วยกล่องสี เช่น `Player [cs]`, `Scene [unity]`, `Model [FBX]` ใน list,
grid, search และ one-column tree ของ Project Browser. คงตัวพิมพ์เล็ก–ใหญ่ของชื่อและนามสกุลจริง.
ใช้กล่องวาดด้วย IMGUI และข้อความสีขาวจัดกึ่งกลางทั้งสองแกน ไม่ใช่ภาพที่สร้างขึ้น.
กล่องสูง 14px พร้อม padding แนวนอน 5px ต่อข้าง และเว้นจากชื่อ 6px.
ไม่เปลี่ยนชื่อไฟล์/asset บนดิสก์.
โฟลเดอร์และ sub-assets เช่น sprite/animation clip ภายในไฟล์ไม่ถูกเติมนามสกุลปลอม.
ไฟล์ที่ไม่มีนามสกุลยังแสดงชื่อเดิม; ไฟล์ที่ Unity ซ่อนจาก Project window เช่น `.meta` ยังคงถูกซ่อน.
ชื่อยาวยังถูกตัดตามพื้นที่ด้วย renderer ของ Unity; ขยายพื้นที่หรือดู tooltip เพื่ออ่านชื่อเต็ม.

ขณะ Rename (F2 / context menu / คลิกชื่อ) ช่องแก้ไขมีเฉพาะชื่อหลัก ไม่มีนามสกุลให้แก้ แต่กล่องนามสกุลยังแสดงอยู่.
เปลี่ยนเฉพาะ caption ช่วง Repaint แล้วคืน cache ทันทีใน finally; ทุก input event ใช้ชื่อเดิมของ Unity
และกลไก Rename ของ Unity เก็บนามสกุลไฟล์เดิมไว้.

`FileNames/FileExtensionBadge.cs` กำหนดสีสำหรับรายการที่ตกลงไว้ รวม `.txt`, `.md`, `.csv`, `.xml`,
`.yaml`/`.yml`, `.bytes`, `.rsp` ซึ่งเป็นส่วนหนึ่งของ workflow. ชนิดที่ไม่อยู่ในรายการเข้า `else`
ใช้สีเทา `#60646C` และยังแสดงนามสกุลจริง ไม่แทนข้อความด้วย Other. Lookup สีไม่แยกตัวพิมพ์เล็ก–ใหญ่.

Unity ไม่มี public API สำหรับเปลี่ยน label ของ Project Browser จึงใช้ reflection กับ cache ชื่อใน Editor
และคืนค่าก่อน assembly reload หรือเมื่อปิดฟังก์ชัน. โครงสร้างภายในอาจเปลี่ยนใน Unity รุ่นอนาคต;
ข้อผิดพลาดจะแสดงใน Preferences. ไอคอนใช้สินทรัพย์ของแพ็กเกจที่ติดตั้ง จึงต้องเก็บแพ็กเกจนี้ไว้.

## โครงสร้าง

- `Git/GitAssetStatus.cs`: อ่าน/แปล porcelain status รวม meta และโฟลเดอร์
- `Git/UnityVersionControlIcons.cs`: โหลดไอคอนและ geometry จาก UVCS
- `FileNames/ProjectFileNames.cs`: caption และ Rename ใน Project Browser
- `FileNames/FileExtensionBadge.cs`: กล่อง ฟอนต์ ระยะห่าง และตารางสีพร้อม fallback
- `ProjectWindowSettingsWindow.cs`: หน้าต่าง Settings, preview และรูปแบบนามสกุล (บันทึกแยกตามโปรเจกต์)
- `ProjectWindowEnhancements.cs`: lifecycle, callback, menu และ preferences
