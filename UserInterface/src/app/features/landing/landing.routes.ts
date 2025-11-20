import { Routes } from '@angular/router';
import { HomeComponent } from './home/home.component';
import { PricingComponent } from './pricing/pricing.component';
import { ContactComponent } from './contact/contact.component';
import { LandingComponent } from './landing.component';
export const routes: Routes = [
    {path: '', component: LandingComponent},
    {path: 'home', component:HomeComponent},
    {path: 'pricing', component:PricingComponent},
    {path: 'contact', component:ContactComponent},
    

];
