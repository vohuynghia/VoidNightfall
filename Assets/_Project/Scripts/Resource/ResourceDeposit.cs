using System.Collections.Generic;
using UnityEngine;

public class ResourceDeposit : MonoBehaviour
{
	public static readonly List<ResourceDeposit> AllDeposits = new();

	[Header("Deposit Settings")]
	public ResourceType ResourceType = ResourceType.Carbonium;
	[SerializeField] private int _maxAmount = 5000;
	[SerializeField] private float _interactRadius = 3.5f;

	public int RemainingAmount { get; private set; }
	public float InteractRadius => _interactRadius;
	public bool IsOccupiedByMiner { get; set; }
	public bool IsDepleted => RemainingAmount <= 0;

	private Vector3 _initialScale;

	private void OnEnable()
	{
		if (!AllDeposits.Contains(this)) AllDeposits.Add(this);
	}

	private void OnDisable()
	{
		AllDeposits.Remove(this);
	}

	private void Awake()
	{
		RemainingAmount = _maxAmount;
		_initialScale = transform.localScale;
	}

	/// <summary>
	/// Rút m?t l??ng tài nguyên t? v?a qu?ng. Tr? v? l??ng th?c t? rút ???c.
	/// </summary>
	public int Extract(int requestedAmount)
	{
		if (IsDepleted || requestedAmount <= 0) return 0;

		int extracted = Mathf.Min(requestedAmount, RemainingAmount);
		RemainingAmount -= extracted;

		// Thu nh? nh? v?a qu?ng khi s?p c?n ?? t?o ph?n h?i th? giác
		float ratio = Mathf.Clamp((float)RemainingAmount / _maxAmount, 0.35f, 1f);
		transform.localScale = _initialScale * ratio;

		if (RemainingAmount <= 0)
		{
			Debug.Log($"[ResourceDeposit] V?a qu?ng {ResourceType} t?i {transform.position} ?ã c?n ki?t!");
			Destroy(gameObject);
		}

		return extracted;
	}

	/// <summary>
	/// Tìm v?a qu?ng g?n m?t v? trí nh?t (dùng cho c? BuildingPlacer và Totem Skill)
	/// </summary>
	public static ResourceDeposit FindDepositAt(Vector3 position, float searchRadius, ResourceType? requiredType = null, bool mustBeUnoccupied = false)
	{
		ResourceDeposit best = null;
		float minDist = float.MaxValue;

		foreach (var dep in AllDeposits)
		{
			if (dep == null || dep.IsDepleted) continue;
			if (mustBeUnoccupied && dep.IsOccupiedByMiner) continue;
			if (requiredType.HasValue && dep.ResourceType != requiredType.Value) continue;

			float effectiveRadius = Mathf.Max(searchRadius, dep.InteractRadius);
			float dist = Vector3.Distance(
				new Vector3(position.x, 0f, position.z),
				new Vector3(dep.transform.position.x, 0f, dep.transform.position.z)
			);

			if (dist <= effectiveRadius && dist < minDist)
			{
				minDist = dist;
				best = dep;
			}
		}
		return best;
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = ResourceType == ResourceType.Carbonium ? Color.cyan : new Color(1f, 0.6f, 0f);
		Gizmos.DrawWireSphere(transform.position, _interactRadius);
	}
}