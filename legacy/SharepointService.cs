// Decompiled with JetBrains decompiler
// Type: Application.Sharepoint.SharepointService
// Assembly: Application.Sharepoint, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: C616B7E9-9DF4-435B-9E4C-1776DEF2AB17
// Assembly location: C:\Work\Hofstädter\SharePointDataLoaderService\Application.Sharepoint.dll

using Application.DataContracts;
using Microsoft.SharePoint.Client;
using Serilog;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Linq.Expressions;
using System.Net;
using System.Reflection;
using System.Security;

#nullable disable
namespace Application.Sharepoint;

public class SharepointService
{
  private readonly string _userName;
  private readonly SecureString _password;

  public SharepointService()
  {
    this._userName = ConfigurationManager.AppSettings["UserName"];
    this._password = this.GetSecurePassword(ConfigurationManager.AppSettings["Password"]);
  }

  public void UpdateProductList(List<Product> productList)
  {
    if (productList == null || !productList.Any<Product>())
      return;
    ClientContext clientContext = new ClientContext(ConfigurationManager.AppSettings["SpsUrl"]);
    try
    {
      clientContext.AuthenticationMode = ClientAuthenticationMode.Default;
      clientContext.Credentials = (ICredentials) new SharePointOnlineCredentials(this._userName, this._password);
      clientContext.RequestTimeout = -1;
      List byTitle = clientContext.Web.Lists.GetByTitle("Cikkek");
      foreach (Product product in productList)
      {
        // ISSUE: object of a compiler-generated type is created
        // ISSUE: variable of a compiler-generated type
        SharepointService.\u003C\u003Ec__DisplayClass3_0 cDisplayClass30 = new SharepointService.\u003C\u003Ec__DisplayClass3_0();
        // ISSUE: reference to a compiler-generated field
        cDisplayClass30.product = product;
        // ISSUE: reference to a compiler-generated field
        ListItemCollection items = byTitle.GetItems(new CamlQuery()
        {
          ViewXml = $"<View><Query><Where><Eq><FieldRef Name='ProductCode'/> <Value Type='Text'>{cDisplayClass30.product.ProductCode}</Value></Eq></Where></Query><ViewFields><FieldRef Name='ProductCode' /><FieldRef Name='PartnerProdCode' /><FieldRef Name='Title' /><FieldRef Name='Deleted' /><FieldRef Name='Me' /><FieldRef Name='ID' /></ViewFields></View>"
        });
        clientContext.Load<ListItemCollection>(items);
        clientContext.ExecuteQueryRetry();
        ParameterExpression parameterExpression;
        // ISSUE: method reference
        // ISSUE: field reference
        // ISSUE: method reference
        ListItem listItem = items.FirstOrDefault<ListItem>(Expression.Lambda<Func<ListItem, bool>>((Expression) Expression.Equal((Expression) Expression.Call(i.FieldValues["ProductCode"], (MethodInfo) MethodBase.GetMethodFromHandle(__methodref (object.ToString)), Array.Empty<Expression>()), (Expression) Expression.Property((Expression) Expression.Field((Expression) Expression.Constant((object) cDisplayClass30, typeof (SharepointService.\u003C\u003Ec__DisplayClass3_0)), FieldInfo.GetFieldFromHandle(__fieldref (SharepointService.\u003C\u003Ec__DisplayClass3_0.product))), (MethodInfo) MethodBase.GetMethodFromHandle(__methodref (Product.get_ProductCode)))), parameterExpression));
        if (listItem == null)
        {
          ListItemCreationInformation parameters = new ListItemCreationInformation();
          listItem = byTitle.AddItem(parameters);
          // ISSUE: reference to a compiler-generated field
          listItem["ProductCode"] = (object) cDisplayClass30.product.ProductCode;
          // ISSUE: reference to a compiler-generated field
          listItem["PartnerProdCode"] = (object) cDisplayClass30.product.PartnerProdCode;
          // ISSUE: reference to a compiler-generated field
          listItem["Title"] = (object) cDisplayClass30.product.Title;
          // ISSUE: reference to a compiler-generated field
          listItem["Me"] = (object) cDisplayClass30.product.Me;
          listItem["Deleted"] = (object) false;
        }
        else
        {
          // ISSUE: reference to a compiler-generated field
          // ISSUE: reference to a compiler-generated field
          if (listItem["Title"]?.ToString() != cDisplayClass30.product.Title || listItem["Me"]?.ToString() != cDisplayClass30.product.Me || (bool) listItem["Deleted"])
          {
            // ISSUE: reference to a compiler-generated field
            listItem["Title"] = (object) cDisplayClass30.product.Title;
            // ISSUE: reference to a compiler-generated field
            listItem["Me"] = (object) cDisplayClass30.product.Me;
            listItem["Deleted"] = (object) false;
          }
        }
        listItem.Update();
        clientContext.ExecuteQueryRetry();
      }
      clientContext.ExecuteQueryRetry();
    }
    catch (Exception ex)
    {
      Log.Error(ex, "Updating product list items error.");
    }
    finally
    {
      clientContext.Dispose();
    }
  }

  public void UpdateCustomerList(List<Customer> customerList)
  {
    if (customerList == null || !customerList.Any<Customer>())
      return;
    ClientContext clientContext = new ClientContext(ConfigurationManager.AppSettings["SpsUrl"]);
    try
    {
      clientContext.AuthenticationMode = ClientAuthenticationMode.Default;
      clientContext.Credentials = (ICredentials) new SharePointOnlineCredentials(this._userName, this._password);
      clientContext.RequestTimeout = -1;
      List byTitle = clientContext.Web.Lists.GetByTitle("Vevok");
      foreach (Customer customer in customerList)
      {
        // ISSUE: object of a compiler-generated type is created
        // ISSUE: variable of a compiler-generated type
        SharepointService.\u003C\u003Ec__DisplayClass4_0 cDisplayClass40 = new SharepointService.\u003C\u003Ec__DisplayClass4_0();
        // ISSUE: reference to a compiler-generated field
        cDisplayClass40.customer = customer;
        // ISSUE: reference to a compiler-generated field
        ListItemCollection items = byTitle.GetItems(new CamlQuery()
        {
          ViewXml = $"<View><Query><Where><Eq><FieldRef Name='VevoKod'/> <Value Type='Number'>{cDisplayClass40.customer.CustomerCode}</Value></Eq></Where></Query><ViewFields><FieldRef Name='VevoKod' /><FieldRef Name='Zip' /><FieldRef Name='Title' /><FieldRef Name='Deleted' /><FieldRef Name='Settlement' /><FieldRef Name='ID' /><FieldRef Name='Address' /><FieldRef Name='Telefon' /><FieldRef Name='Mobil' /></ViewFields></View>"
        });
        clientContext.Load<ListItemCollection>(items);
        clientContext.ExecuteQueryRetry();
        ParameterExpression parameterExpression;
        // ISSUE: method reference
        // ISSUE: field reference
        // ISSUE: method reference
        ListItem listItem = items.FirstOrDefault<ListItem>(Expression.Lambda<Func<ListItem, bool>>((Expression) Expression.Equal((Expression) Expression.Call(i.FieldValues["VevoKod"], (MethodInfo) MethodBase.GetMethodFromHandle(__methodref (object.ToString)), Array.Empty<Expression>()), (Expression) Expression.Property((Expression) Expression.Field((Expression) Expression.Constant((object) cDisplayClass40, typeof (SharepointService.\u003C\u003Ec__DisplayClass4_0)), FieldInfo.GetFieldFromHandle(__fieldref (SharepointService.\u003C\u003Ec__DisplayClass4_0.customer))), (MethodInfo) MethodBase.GetMethodFromHandle(__methodref (Customer.get_CustomerCode)))), parameterExpression));
        if (listItem == null)
        {
          ListItemCreationInformation parameters = new ListItemCreationInformation();
          listItem = byTitle.AddItem(parameters);
          // ISSUE: reference to a compiler-generated field
          listItem["VevoKod"] = (object) cDisplayClass40.customer.CustomerCode;
          // ISSUE: reference to a compiler-generated field
          listItem["Title"] = (object) cDisplayClass40.customer.Title;
          // ISSUE: reference to a compiler-generated field
          listItem["Zip"] = (object) cDisplayClass40.customer.Zip;
          // ISSUE: reference to a compiler-generated field
          listItem["Settlement"] = (object) cDisplayClass40.customer.Settlement;
          // ISSUE: reference to a compiler-generated field
          listItem["Address"] = (object) cDisplayClass40.customer.Address;
          listItem["Deleted"] = (object) false;
        }
        else
        {
          // ISSUE: reference to a compiler-generated field
          // ISSUE: reference to a compiler-generated field
          // ISSUE: reference to a compiler-generated field
          // ISSUE: reference to a compiler-generated field
          if (listItem["Title"]?.ToString() != cDisplayClass40.customer.Title || listItem["Zip"]?.ToString() != cDisplayClass40.customer.Zip || listItem["Settlement"]?.ToString() != cDisplayClass40.customer.Settlement || listItem["Address"]?.ToString() != cDisplayClass40.customer.Address || (bool) listItem["Deleted"])
          {
            // ISSUE: reference to a compiler-generated field
            listItem["Title"] = (object) cDisplayClass40.customer.Title;
            // ISSUE: reference to a compiler-generated field
            listItem["Zip"] = (object) cDisplayClass40.customer.Zip;
            // ISSUE: reference to a compiler-generated field
            listItem["Settlement"] = (object) cDisplayClass40.customer.Settlement;
            // ISSUE: reference to a compiler-generated field
            listItem["Address"] = (object) cDisplayClass40.customer.Address;
            listItem["Deleted"] = (object) false;
          }
        }
        listItem.Update();
        clientContext.ExecuteQueryRetry();
      }
      clientContext.ExecuteQueryRetry();
    }
    catch (Exception ex)
    {
      Log.Error(ex, "Updating customer list items error.");
    }
    finally
    {
      clientContext.Dispose();
    }
  }

  public void UpdateSuppliersList(List<Supplier> supplierList)
  {
    if (supplierList == null || !supplierList.Any<Supplier>())
      return;
    ClientContext clientContext = new ClientContext(ConfigurationManager.AppSettings["SpsUrl"]);
    try
    {
      clientContext.AuthenticationMode = ClientAuthenticationMode.Default;
      clientContext.Credentials = (ICredentials) new SharePointOnlineCredentials(this._userName, this._password);
      clientContext.RequestTimeout = -1;
      List byTitle = clientContext.Web.Lists.GetByTitle("Szallitok");
      foreach (Supplier supplier in supplierList)
      {
        // ISSUE: object of a compiler-generated type is created
        // ISSUE: variable of a compiler-generated type
        SharepointService.\u003C\u003Ec__DisplayClass5_0 cDisplayClass50 = new SharepointService.\u003C\u003Ec__DisplayClass5_0();
        // ISSUE: reference to a compiler-generated field
        cDisplayClass50.supplier = supplier;
        // ISSUE: reference to a compiler-generated field
        ListItemCollection items = byTitle.GetItems(new CamlQuery()
        {
          ViewXml = $"<View><Query><Where><Eq><FieldRef Name='SzallitoKod'/> <Value Type='Number'>{cDisplayClass50.supplier.SupplierCode}</Value></Eq></Where></Query><ViewFields><FieldRef Name='SzallitoKod' /><FieldRef Name='Title' /><FieldRef Name='Deleted' /><FieldRef Name='ID' /></ViewFields></View>"
        });
        clientContext.Load<ListItemCollection>(items);
        clientContext.ExecuteQueryRetry();
        ParameterExpression parameterExpression;
        // ISSUE: method reference
        // ISSUE: field reference
        // ISSUE: method reference
        ListItem listItem = items.FirstOrDefault<ListItem>(Expression.Lambda<Func<ListItem, bool>>((Expression) Expression.Equal((Expression) Expression.Call(i.FieldValues["SzallitoKod"], (MethodInfo) MethodBase.GetMethodFromHandle(__methodref (object.ToString)), Array.Empty<Expression>()), (Expression) Expression.Property((Expression) Expression.Field((Expression) Expression.Constant((object) cDisplayClass50, typeof (SharepointService.\u003C\u003Ec__DisplayClass5_0)), FieldInfo.GetFieldFromHandle(__fieldref (SharepointService.\u003C\u003Ec__DisplayClass5_0.supplier))), (MethodInfo) MethodBase.GetMethodFromHandle(__methodref (Supplier.get_SupplierCode)))), parameterExpression));
        if (listItem == null)
        {
          ListItemCreationInformation parameters = new ListItemCreationInformation();
          listItem = byTitle.AddItem(parameters);
          // ISSUE: reference to a compiler-generated field
          listItem["SzallitoKod"] = (object) cDisplayClass50.supplier.SupplierCode;
          // ISSUE: reference to a compiler-generated field
          listItem["Title"] = (object) cDisplayClass50.supplier.Title;
          listItem["Deleted"] = (object) false;
        }
        else
        {
          // ISSUE: reference to a compiler-generated field
          if (listItem["Title"]?.ToString() != cDisplayClass50.supplier.Title || (bool) listItem["Deleted"])
          {
            // ISSUE: reference to a compiler-generated field
            listItem["Title"] = (object) cDisplayClass50.supplier.Title;
            listItem["Deleted"] = (object) false;
          }
        }
        listItem.Update();
        clientContext.ExecuteQueryRetry();
      }
      clientContext.ExecuteQueryRetry();
    }
    catch (Exception ex)
    {
      Log.Error(ex, "Updating supplier list items error.");
    }
    finally
    {
      clientContext.Dispose();
    }
  }

  private SecureString GetSecurePassword(string password)
  {
    SecureString securePassword = new SecureString();
    foreach (char c in password)
      securePassword.AppendChar(c);
    return securePassword;
  }
}
