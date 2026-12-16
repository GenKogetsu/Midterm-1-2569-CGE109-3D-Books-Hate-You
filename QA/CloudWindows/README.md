# Books Hate You บน Windows

เปิด `Builds/Windows/BooksHateYou.exe` พร้อมโฟลเดอร์ข้อมูลและ DLL ข้างตัวเกม หรือกด Play จาก `Assets/Scenes/Startup.unity` หรือ `Assets/Scenes/MainMenu.unity` ใน Unity 6000.7.0f1 การเปิดด่านตรงใน Editor เหมาะกับการทดสอบฉาก เพราะระบบบัญชีเริ่มที่เมนู

## ลองเล่นและตรวจเซฟ

1. เลือก Sign in with Google หรือ GitHub ยืนยันในเบราว์เซอร์แล้วกลับเข้าเกม ตัวเกมใช้พอร์ตในเครื่อง `127.0.0.1:43827` เปิดเกมทีละหน้าต่างระหว่างล็อกอิน
2. กด New Game เริ่มที่ LibraryRoom เดินไปจุดที่จำได้ กด Esc แล้วเลือก Save รอให้ขึ้น Game saved ก่อนเดินต่อ
3. กด Esc แล้วเลือก Load Save เพื่อตรวจว่าตัวละครกลับไปที่ตำแหน่งและทิศเดิม ลองเข้า Stair แล้วไป LibraryMaze เพื่อตรวจการเซฟหลังผ่านประตู
4. เมื่อผู้เล่นตาย ให้ลอง Restart หรือ Load Save กุญแจต้องเก็บใหม่ จำนวนครั้งที่ตายและความสำเร็จที่ปลดล็อกยังอยู่ในรอบเดิม
5. เดินออกจากจุดเซฟ กด Esc แล้วกด Hold to Exit ค้างจนแถบเต็ม ลอง Cancel แล้วจึงเลือก Save and Exit เมื่อเปิดใหม่ให้กด Continue เพื่อตรวจตำแหน่งล่าสุด
6. จบเกมก่อนเปิด Leaderboard ตารางเลือกรอบที่ตายน้อยที่สุดของแต่ละบัญชี ถ้าเท่ากันจะใช้รอบที่เร็วก่อน กด Deaths เพื่อสลับ ASC และ DESC ชื่อข้าง UID ใช้รหัสย่อ 8 ตัว อีเมลไม่ปรากฏบนตาราง
7. กด Log Out ก่อนให้เพื่อนเล่นเครื่องเดียวกัน ใช้บัญชีคนละอีเมลและตรวจชื่อที่เบราว์เซอร์เลือก โดยเฉพาะเมื่อ GitHub จำผู้ใช้คนก่อน

**หนึ่งบัญชีมีหนึ่งเซฟปัจจุบัน** การยืนยัน Start New Game จะเริ่มรอบใหม่ รีเซ็ตเวลา จำนวนครั้งที่ตาย ความสำเร็จ และตำแหน่ง ประวัติรอบเก่ายังอยู่ในฐานข้อมูล

**เมื่อขาดอินเทอร์เน็ต** เล่นต่อในรอบที่โหลดไว้ได้ ตำแหน่งที่บันทึกไม่สำเร็จจะไม่ถูกส่งซ้ำอัตโนมัติ กด Save อีกครั้งเมื่อออนไลน์ สถิติและความสำเร็จที่รอส่งอยู่ในหน่วยความจำ การปิดเกมหรือออกจากบัญชีก่อนส่งสำเร็จอาจทำให้ส่วนที่ค้างหาย

## สำหรับผู้พัฒนา

- [API และตัวอย่าง request](https://books-hate-you-api.vercel.app/docs) และ [สถานะการเชื่อมฐานข้อมูล](https://books-hate-you-api.vercel.app/health)
- [คลัง API ส่วนตัวและ ER diagram](https://github.com/GenKogetsu/BooksHateYouAPI) เก็บสำเนาไว้ที่ `DIT109 Data Base/FinalProject/BooksHateYouAPI`
- [Supabase](https://supabase.com/dashboard/project/ioodygfbvzqrcjdcmyub) ใช้ schema `game` มี RLS ทั้ง 8 ตาราง ติดตั้งสคีมาและบทบาท API แล้ว ห้ามรันสคริปต์สร้างซ้ำบนโปรเจกต์นี้
- [Vercel](https://vercel.com/gen-kogetsu/books-hate-you-api) ตั้งตัวแปรเฉพาะ Production การ push ไป main ของคลัง API จะเริ่ม deploy ใหม่
- [Google Auth](https://console.cloud.google.com/auth/audience?project=books-hate-you) และ [GitHub OAuth](https://github.com/settings/applications/4108592) ส่งกลับไปที่ `https://ioodygfbvzqrcjdcmyub.supabase.co/auth/v1/callback` จากนั้น Supabase ส่งรหัสชั่วคราวกลับ Unity ผ่าน loopback
- `Assets/Resources/BooksCloud.json` มีเฉพาะ URL และ publishable key เก็บรหัสฐานข้อมูลใน Vercel และ OAuth secrets ใน Supabase เท่านั้น
- การทดสอบในเครื่องให้ใช้คำสั่งใน README ของ API การทดสอบสร้าง PostgreSQL ชั่วคราวและใช้บัญชีจำลองแยกจากผู้เล่นจริง

## สร้างตัวเล่นทดสอบใหม่

ปิด Editor ของโปรเจกต์นี้ก่อน ใช้ Unity CLI จากรากโปรเจกต์ใน PowerShell เลือกโฟลเดอร์ปลายทางว่าง คำสั่งนี้ใช้ Mono เฉพาะขั้นตอนสร้างตัวเล่นทดสอบ

```powershell
unity build . --target StandaloneWindows64 --editor-version 6000.7.0f1 --execute-method WindowsBuildSetup.BuildMonoPlayer --output "$PWD\Builds\WindowsTest\BooksHateYou.exe" --allow-dirty-build
```
