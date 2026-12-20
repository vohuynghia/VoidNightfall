using UnityEngine;

public enum TurretWeaponType
{
	RapidBullet,   // Short-Range Turret: Bắn đạn năng lượng (CellAmmo1)
	HeavyMissile,  // Long-Range Turret: Bắn tên lửa nổ lan (CellAmmo2)
	Flamethrower   // Flamethrower Turret: Phun lửa liên tục tầm gần
}

public enum TurretAmmoType
{
	None,          // Không dùng đạn (Flamethrower)
	CellAmmo1,     // Đạn năng lượng tiêu chuẩn cho Short-Range Turret
	CellAmmo2      // Đạn tên lửa hạng nặng cho Long-Range Turret
}

[CreateAssetMenu(fileName = "TurretData", menuName = "VoidNightfall/Turret Data")]
public class TurretData : ScriptableObject
{
	[Header("Weapon Classification")]
	public TurretWeaponType WeaponType = TurretWeaponType.RapidBullet;
	public TurretAmmoType AmmoType = TurretAmmoType.CellAmmo1;
	public int AmmoPerShot = 1;           // Số lượng CellAmmo tiêu thụ mỗi phát (dự phòng cho hệ thống kho đạn)

	[Header("Combat")]
	public float DetectionRange = 10f;    // Tầm phát hiện & tấn công enemy
	public float FireRate = 0.25f;        // Giây giữa các phát bắn (0.25s = 4 phát/giây)
	public float BulletSpeed = 28f;
	public float BulletDamage = 15f;

	[Header("Missile AOE (Chỉ dùng cho HeavyMissile)")]
	public float ExplosionRadius = 4.0f;  // Bán kính nổ lan của tên lửa CellAmmo2

	[Header("Flamethrower (Chỉ dùng cho Flamethrower)")]
	public float FlameConeAngle = 35f;    // Góc tỏa của luồng lửa

	[Header("Rotation")]
	public float RotateSpeed = 10f;       // Tốc độ xoay nòng súng
}