import { Component, OnInit } from '@angular/core';
import { RouterModule } from '@angular/router';
import { ToasterComponent } from './shared/components/ui/toaster/toaster.component';

@Component({
  selector: 'app-root',
  imports: [RouterModule, ToasterComponent],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css',
})
export class AppComponent implements OnInit {
  ngOnInit(): void {
    const savedDir = localStorage.getItem('dir');
    if (savedDir === 'rtl') {
      document.documentElement.setAttribute('dir', 'rtl');
    }
  }
}
