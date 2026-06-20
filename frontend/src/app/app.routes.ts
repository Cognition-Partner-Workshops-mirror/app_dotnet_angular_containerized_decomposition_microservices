import { Routes } from '@angular/router';
import { InventoryListComponent } from './components/inventory-list/inventory-list.component';
import { InventoryDetailComponent } from './components/inventory-detail/inventory-detail.component';
import { StockAdjustmentComponent } from './components/stock-adjustment/stock-adjustment.component';

// Route configuration for the inventory micro-frontend module.
// These routes are designed to be consumed by the Angular shell host
// via Module Federation or loaded standalone.
export const INVENTORY_ROUTES: Routes = [
  { path: '', component: InventoryListComponent },
  { path: ':id', component: InventoryDetailComponent },
  { path: ':id/adjust', component: StockAdjustmentComponent }
];
