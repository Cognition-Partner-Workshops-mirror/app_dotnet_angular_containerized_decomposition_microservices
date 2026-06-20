import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { InventoryService } from '../../services/inventory.service';
import { InventoryItem, StockMovement, UpdateInventoryItem } from '../../models/inventory.model';

// Detail view for a single inventory item — shows item metadata,
// stock movement history, and an inline edit form for item properties.
@Component({
  selector: 'app-inventory-detail',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule],
  templateUrl: './inventory-detail.component.html',
  styleUrls: ['./inventory-detail.component.css']
})
export class InventoryDetailComponent implements OnInit {
  item: InventoryItem | null = null;
  movements: StockMovement[] = [];
  loading = true;
  editing = false;
  error: string | null = null;
  successMessage: string | null = null;

  // Edit form model
  editModel: UpdateInventoryItem = {};

  constructor(
    private route: ActivatedRoute,
    private inventoryService: InventoryService
  ) {}

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    this.loadItem(id);
    this.loadMovements(id);
  }

  // Loads the inventory item details
  loadItem(id: number): void {
    this.inventoryService.getById(id).subscribe({
      next: (item) => {
        this.item = item;
        this.loading = false;
      },
      error: () => {
        this.error = 'Failed to load inventory item';
        this.loading = false;
      }
    });
  }

  // Loads stock movement history for the item
  loadMovements(id: number): void {
    this.inventoryService.getMovements(id).subscribe({
      next: (movements) => this.movements = movements,
      error: () => console.error('Failed to load movements')
    });
  }

  // Enters edit mode with current values pre-populated
  startEdit(): void {
    if (!this.item) return;
    this.editModel = {
      productName: this.item.productName ?? undefined,
      reorderLevel: this.item.reorderLevel,
      reorderQuantity: this.item.reorderQuantity,
      unitCost: this.item.unitCost,
      warehouseLocation: this.item.warehouseLocation ?? undefined,
      isActive: this.item.isActive,
      isDiscontinued: this.item.isDiscontinued
    };
    this.editing = true;
    this.successMessage = null;
  }

  cancelEdit(): void {
    this.editing = false;
  }

  // Saves the updated inventory item metadata
  saveEdit(): void {
    if (!this.item) return;
    this.inventoryService.update(this.item.id, this.editModel).subscribe({
      next: () => {
        this.editing = false;
        this.successMessage = 'Item updated successfully';
        this.loadItem(this.item!.id);
      },
      error: () => {
        this.error = 'Failed to update item';
      }
    });
  }
}
