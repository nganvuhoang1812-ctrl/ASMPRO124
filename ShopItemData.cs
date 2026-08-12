using UnityEngine;

[CreateAssetMenu(
    fileName = "Food_New",
    menuName = "Magic Shop/Food Item"
)]
public class ShopItemData : ScriptableObject
{
    [Header("Loại Food")]
    [Tooltip("Loại Food sẽ được áp dụng cho Player sau khi mua.")]
    public FoodType foodType = FoodType.Apple;

    [Header("Thông tin hiển thị")]
    public string itemID = "food_01";
    public string itemName = "Apple";

    [TextArea(2, 4)]
    public string description;

    [Header("Hình ảnh")]
    public Sprite icon;

    [Header("Giá bán")]
    [Min(0)]
    public int price = 50;

    [Header("Tỉ lệ xuất hiện")]
    [Tooltip("Trọng số random của Food trong Shop.")]
    [Min(0f)]
    public float saleWeight = 1f;
}