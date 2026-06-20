import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  InventoryItem,
  CreateInventoryItem,
  UpdateInventoryItem,
  StockMovement,
  StockAdjustment
} from '../models/inventory.model';

// Service layer for inventory API communication.
// Routes through the API gateway at /api/inventory.
@Injectable({
  providedIn: 'root'
})
export class InventoryService {
  // Base URL points to the YARP API gateway which proxies to inventory-service
  private readonly baseUrl = '/api/inventory/api/inventory';

  constructor(private http: HttpClient) {}

  // Fetches all inventory items
  getAll(): Observable<InventoryItem[]> {
    return this.http.get<InventoryItem[]>(this.baseUrl);
  }

  // Fetches a single inventory item by ID with recent movement history
  getById(id: number): Observable<InventoryItem> {
    return this.http.get<InventoryItem>(`${this.baseUrl}/${id}`);
  }

  // Fetches inventory by product ID (cross-service lookup)
  getByProductId(productId: number): Observable<InventoryItem> {
    return this.http.get<InventoryItem>(`${this.baseUrl}/by-product/${productId}`);
  }

  // Fetches items where stock is at or below the reorder level
  getLowStock(): Observable<InventoryItem[]> {
    return this.http.get<InventoryItem[]>(`${this.baseUrl}/low-stock`);
  }

  // Creates a new inventory item
  create(item: CreateInventoryItem): Observable<InventoryItem> {
    return this.http.post<InventoryItem>(this.baseUrl, item);
  }

  // Updates metadata for an existing inventory item
  update(id: number, item: UpdateInventoryItem): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, item);
  }

  // Records a stock adjustment and updates quantity on hand
  adjustStock(id: number, adjustment: StockAdjustment): Observable<StockMovement> {
    return this.http.post<StockMovement>(`${this.baseUrl}/${id}/adjust-stock`, adjustment);
  }

  // Fetches stock movement history for an inventory item
  getMovements(id: number): Observable<StockMovement[]> {
    return this.http.get<StockMovement[]>(`${this.baseUrl}/${id}/movements`);
  }

  // Deletes an inventory item
  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
