// Inventory item model — mirrors the API's InventoryItemDto
export interface InventoryItem {
  id: number;
  productId: number;
  sku: string;
  productName: string | null;
  quantityOnHand: number;
  reorderLevel: number;
  reorderQuantity: number;
  unitCost: number;
  warehouseLocation: string | null;
  isActive: boolean;
  isDiscontinued: boolean;
  createdDate: string;
  updatedDate: string;
  isLowStock: boolean;
}

// DTO for creating a new inventory item
export interface CreateInventoryItem {
  productId: number;
  sku: string;
  productName?: string;
  quantityOnHand: number;
  reorderLevel: number;
  reorderQuantity: number;
  unitCost: number;
  warehouseLocation?: string;
}

// DTO for updating an existing inventory item
export interface UpdateInventoryItem {
  productName?: string;
  reorderLevel?: number;
  reorderQuantity?: number;
  unitCost?: number;
  warehouseLocation?: string;
  isActive?: boolean;
  isDiscontinued?: boolean;
}

// Stock movement history entry
export interface StockMovement {
  id: number;
  inventoryItemId: number;
  movementType: string;
  quantity: number;
  reason: string | null;
  referenceNumber: string | null;
  movementDate: string;
  performedBy: string | null;
}

// DTO for recording a stock adjustment
export interface StockAdjustment {
  quantity: number;
  movementType: string;
  reason?: string;
  referenceNumber?: string;
}

// Available movement types for stock adjustments
export const MOVEMENT_TYPES = [
  'Receipt',
  'Issue',
  'AdjustmentIn',
  'AdjustmentOut',
  'Return',
  'Transfer'
] as const;
