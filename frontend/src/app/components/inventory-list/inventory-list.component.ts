import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { InventoryService } from '../../services/inventory.service';
import { InventoryItem } from '../../models/inventory.model';

// Displays a filterable table of all inventory items with low-stock highlighting.
// Provides navigation to detail view and quick access to stock adjustment.
@Component({
  selector: 'app-inventory-list',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule],
  templateUrl: './inventory-list.component.html',
  styleUrls: ['./inventory-list.component.css']
})
export class InventoryListComponent implements OnInit {
  items: InventoryItem[] = [];
  filteredItems: InventoryItem[] = [];
  searchTerm = '';
  showLowStockOnly = false;
  loading = true;
  error: string | null = null;

  constructor(private inventoryService: InventoryService) {}

  ngOnInit(): void {
    this.loadItems();
  }

  // Loads all inventory items from the API
  loadItems(): void {
    this.loading = true;
    this.error = null;
    this.inventoryService.getAll().subscribe({
      next: (items) => {
        this.items = items;
        this.applyFilter();
        this.loading = false;
      },
      error: (err) => {
        this.error = 'Failed to load inventory items';
        this.loading = false;
        console.error('Error loading inventory:', err);
      }
    });
  }

  // Applies search and low-stock filters to the items list
  applyFilter(): void {
    let result = this.items;

    if (this.showLowStockOnly) {
      result = result.filter(item => item.isLowStock);
    }

    if (this.searchTerm.trim()) {
      const term = this.searchTerm.toLowerCase();
      result = result.filter(item =>
        item.sku.toLowerCase().includes(term) ||
        (item.productName?.toLowerCase().includes(term) ?? false) ||
        (item.warehouseLocation?.toLowerCase().includes(term) ?? false)
      );
    }

    this.filteredItems = result;
  }

  // Computes the total inventory valuation
  get totalValuation(): number {
    return this.filteredItems.reduce(
      (sum, item) => sum + item.quantityOnHand * item.unitCost, 0
    );
  }
}
