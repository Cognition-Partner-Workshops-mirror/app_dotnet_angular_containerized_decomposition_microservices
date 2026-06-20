import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { InventoryService } from '../../services/inventory.service';
import { InventoryItem, StockAdjustment, MOVEMENT_TYPES } from '../../models/inventory.model';

// Component for recording stock adjustments (receipts, issues, returns, etc.).
// Validates quantity against available stock for outbound movements.
@Component({
  selector: 'app-stock-adjustment',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule],
  templateUrl: './stock-adjustment.component.html',
  styleUrls: ['./stock-adjustment.component.css']
})
export class StockAdjustmentComponent implements OnInit {
  item: InventoryItem | null = null;
  loading = true;
  submitting = false;
  error: string | null = null;
  successMessage: string | null = null;

  movementTypes = MOVEMENT_TYPES;

  // Form model for the stock adjustment
  adjustment: StockAdjustment = {
    quantity: 1,
    movementType: 'Receipt',
    reason: '',
    referenceNumber: ''
  };

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private inventoryService: InventoryService
  ) {}

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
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

  // Submits the stock adjustment to the API
  submit(): void {
    if (!this.item) return;

    this.submitting = true;
    this.error = null;

    this.inventoryService.adjustStock(this.item.id, this.adjustment).subscribe({
      next: () => {
        this.successMessage = 'Stock adjustment recorded successfully';
        this.submitting = false;
        // Navigate back to detail view after short delay
        setTimeout(() => {
          this.router.navigate(['/inventory', this.item!.id]);
        }, 1500);
      },
      error: (err) => {
        this.error = err.error?.toString() || 'Failed to record stock adjustment';
        this.submitting = false;
      }
    });
  }

  // Returns true if the selected movement type decreases stock
  get isOutbound(): boolean {
    return ['Issue', 'AdjustmentOut', 'Transfer'].includes(this.adjustment.movementType);
  }
}
