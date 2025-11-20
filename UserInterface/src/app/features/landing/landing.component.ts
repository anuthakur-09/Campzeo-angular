import { Component } from '@angular/core';
import { HomeComponent } from './home/home.component';
import { NavbarComponent } from "../../shared/components/navbar/navbar.component";
@Component({
  selector: 'app-landing',
  standalone: true,
  imports: [HomeComponent, NavbarComponent],
  templateUrl: './landing.component.html',
  styleUrl: './landing.component.css'
})
export class LandingComponent {

}
